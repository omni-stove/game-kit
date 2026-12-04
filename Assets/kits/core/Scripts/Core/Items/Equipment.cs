using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class Equipment
    {
        private readonly Dictionary<string, string> _equipped = new Dictionary<string, string>(StringComparer.Ordinal);

        public Equipment(EquipmentSpec spec, StatSheet stats, Inventory inventory)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Stats = stats ?? throw new ArgumentNullException(nameof(stats));
            Inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            Check(spec, stats.Spec, inventory.Catalog);
        }

        public event Action Changed;

        public EquipmentSpec Spec { get; }

        public StatSheet Stats { get; }

        public Inventory Inventory { get; }

        // スロットの並びは Spec の順にそろえ、保存した文字列が着けた順で変わらないようにする。
        public IReadOnlyList<EquippedItem> Equipped
        {
            get
            {
                var list = new List<EquippedItem>(_equipped.Count);
                foreach (var slot in Spec.Slots)
                {
                    if (_equipped.TryGetValue(slot.Id, out var itemId))
                    {
                        list.Add(new EquippedItem(slot.Id, itemId));
                    }
                }

                return list;
            }
        }

        public string ItemIn(string slotId)
        {
            return slotId != null && _equipped.TryGetValue(slotId, out var itemId) ? itemId : null;
        }

        public bool IsEmpty(string slotId)
        {
            return ItemIn(slotId) == null;
        }

        public EquipmentResult CanEquip(string itemId, string slotId)
        {
            return Plan(itemId, slotId, out _);
        }

        // 着いていた物は所持品へ戻す。戻す場所は、着ける物を取り出した後の空きで量る。
        public EquipmentResult TryEquip(string itemId, string slotId)
        {
            var result = Plan(itemId, slotId, out var handle);
            if (result != EquipmentResult.Done)
            {
                return result;
            }

            var slot = Spec.FindSlot(slotId);
            var previous = ItemIn(slot.Id);
            // 所持品の Changed がどの時点で出ても装備側が先に切り替わっているよう、装備を先に変える。
            Put(slot.Id, itemId);
            if (previous != null)
            {
                Inventory.TryExchange(
                    new[] { new ItemCount(itemId, 1) },
                    new[] { new ItemCount(previous, 1) });
            }
            else
            {
                Inventory.TryTake(handle, 1, out _);
            }

            Changed?.Invoke();
            return EquipmentResult.Done;
        }

        public EquipmentResult TryUnequip(string slotId)
        {
            var slot = Spec.FindSlot(slotId);
            if (slot == null)
            {
                return EquipmentResult.UnknownSlot;
            }

            var itemId = ItemIn(slot.Id);
            if (itemId == null)
            {
                return EquipmentResult.SlotEmpty;
            }

            if (Inventory.RoomFor(itemId) < 1)
            {
                return EquipmentResult.InventoryFull;
            }

            Take(slot.Id);
            Inventory.Add(itemId, 1);
            Changed?.Invoke();
            return EquipmentResult.Done;
        }

        // 所持品を通さずに 2 つのスロットの中身を入れ替える。片方が空なら移すだけになる。
        public EquipmentResult TrySwap(string slotId, string otherSlotId)
        {
            var slot = Spec.FindSlot(slotId);
            var other = Spec.FindSlot(otherSlotId);
            if (slot == null || other == null)
            {
                return EquipmentResult.UnknownSlot;
            }

            var itemId = ItemIn(slot.Id);
            var otherItemId = ItemIn(other.Id);
            if (itemId == null && otherItemId == null)
            {
                return EquipmentResult.SlotEmpty;
            }

            if ((itemId != null && !Spec.FindItem(itemId).Fits(other.Id))
                || (otherItemId != null && !Spec.FindItem(otherItemId).Fits(slot.Id)))
            {
                return EquipmentResult.WrongSlot;
            }

            if (ReferenceEquals(slot, other))
            {
                return EquipmentResult.Done;
            }

            Take(slot.Id);
            Take(other.Id);
            if (otherItemId != null)
            {
                Put(slot.Id, otherItemId);
            }

            if (itemId != null)
            {
                Put(other.Id, itemId);
            }

            Changed?.Invoke();
            return EquipmentResult.Done;
        }

        // 保存から戻すときは所持品を触らない。所持品は所持品の保存から戻るため。置けなかった物を返すので、呼ぶ側が所持品へ戻すか捨てるかを決める。
        public IReadOnlyList<EquippedItem> Restore(IReadOnlyList<EquippedItem> saved)
        {
            if (saved == null)
            {
                throw new ArgumentNullException(nameof(saved));
            }

            foreach (var slot in Spec.Slots)
            {
                Take(slot.Id);
            }

            var refused = new List<EquippedItem>();
            foreach (var entry in saved)
            {
                if (entry == null)
                {
                    throw new ArgumentException("saved must not contain null", nameof(saved));
                }

                var slot = Spec.FindSlot(entry.SlotId);
                var item = Spec.FindItem(entry.ItemId);
                if (slot == null || item == null || !item.Fits(slot.Id) || _equipped.ContainsKey(slot.Id))
                {
                    refused.Add(entry);
                    continue;
                }

                Put(slot.Id, item.ItemId);
            }

            Changed?.Invoke();
            return refused;
        }

        private EquipmentResult Plan(string itemId, string slotId, out int handle)
        {
            handle = 0;
            var slot = Spec.FindSlot(slotId);
            if (slot == null)
            {
                return EquipmentResult.UnknownSlot;
            }

            var item = Spec.FindItem(itemId);
            if (item == null)
            {
                return EquipmentResult.NotEquipment;
            }

            if (!item.Fits(slot.Id))
            {
                return EquipmentResult.WrongSlot;
            }

            if (!TryFindStack(item.ItemId, out handle))
            {
                return EquipmentResult.NotCarried;
            }

            var previous = ItemIn(slot.Id);
            if (previous != null && !Inventory.CanExchange(
                    new[] { new ItemCount(item.ItemId, 1) },
                    new[] { new ItemCount(previous, 1) }))
            {
                return EquipmentResult.InventoryFull;
            }

            return EquipmentResult.Done;
        }

        // Inventory.Remove と同じく後ろの山から取り、先に並ぶ山の並びを崩さない。
        private bool TryFindStack(string itemId, out int handle)
        {
            var stacks = Inventory.Stacks;
            for (var i = stacks.Count - 1; i >= 0; i--)
            {
                if (string.Equals(stacks[i].ItemId, itemId, StringComparison.Ordinal))
                {
                    handle = stacks[i].Handle;
                    return true;
                }
            }

            handle = 0;
            return false;
        }

        private void Put(string slotId, string itemId)
        {
            Take(slotId);
            _equipped[slotId] = itemId;
            var sourceId = Spec.SourceIdOf(slotId);
            foreach (var modifier in Spec.FindItem(itemId).Modifiers)
            {
                Stats.Apply(modifier.ToModifier(sourceId));
            }
        }

        private void Take(string slotId)
        {
            if (_equipped.Remove(slotId))
            {
                Stats.RemoveSource(Spec.SourceIdOf(slotId));
            }
        }

        // 着けてから補正を乗せられない・所持品へ戻せないと気づくのでは遅いので、組み合わせを作るときに断る。
        private static void Check(EquipmentSpec spec, StatSheetSpec stats, ItemCatalog catalog)
        {
            foreach (var item in spec.Items)
            {
                if (!catalog.TryFind(item.ItemId, out var listed))
                {
                    throw new ArgumentException("equipment item " + item.ItemId + " is not in the item catalog", nameof(spec));
                }

                if (listed.IsHeld)
                {
                    throw new ArgumentException("equipment item " + item.ItemId + " is a held item, which the inventory does not take back", nameof(spec));
                }

                foreach (var modifier in item.Modifiers)
                {
                    if (stats.Find(modifier.StatId) == null)
                    {
                        throw new ArgumentException("equipment item " + item.ItemId + " changes the unknown stat '" + modifier.StatId + "'", nameof(spec));
                    }
                }
            }
        }
    }
}

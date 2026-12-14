using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 所持品の出し入れは呼ぶ側に任せる。店や宝箱から直に付けるゲームもあり、所持品の形をゲームごとに変えられるようにするため。
    public sealed class GearSlots
    {
        private readonly Dictionary<string, string> _equipped = new Dictionary<string, string>(StringComparer.Ordinal);

        public GearSlots(GearSpec spec, StatSheet stats)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Stats = stats ?? throw new ArgumentNullException(nameof(stats));
            Check(spec, stats.Spec);
        }

        public event Action Changed;

        public GearSpec Spec { get; }

        public StatSheet Stats { get; }

        // スロットの並びは Spec の順にそろえ、保存した文字列が付けた順で変わらないようにする。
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

        public GearResult CanEquip(string itemId, string slotId)
        {
            var slot = Spec.FindSlot(slotId);
            if (slot == null)
            {
                return GearResult.UnknownSlot;
            }

            var item = Spec.FindItem(itemId);
            if (item == null)
            {
                return GearResult.UnknownItem;
            }

            return slot.Accepts(item.ItemKind) ? GearResult.Done : GearResult.WrongKind;
        }

        // 付いていた物は replacedItemId で返し、所持品へ戻すかを呼ぶ側が決める。
        public GearResult TryEquip(string itemId, string slotId, out string replacedItemId)
        {
            replacedItemId = null;
            var result = CanEquip(itemId, slotId);
            if (result != GearResult.Done)
            {
                return result;
            }

            var slot = Spec.FindSlot(slotId);
            var item = Spec.FindItem(itemId);
            replacedItemId = ItemIn(slot.Id);
            if (string.Equals(replacedItemId, item.ItemId, StringComparison.Ordinal))
            {
                return GearResult.Done;
            }

            Put(slot.Id, item);
            Changed?.Invoke();
            return GearResult.Done;
        }

        // 付ける前に差を見せるため、Stats の写しの上でだけ差し替える。itemId が null なら外したときの写しを返す。
        public GearResult TryPreview(string itemId, string slotId, out StatSheet preview)
        {
            preview = null;
            var slot = Spec.FindSlot(slotId);
            if (slot == null)
            {
                return GearResult.UnknownSlot;
            }

            GearItemSpec item = null;
            if (itemId != null)
            {
                var result = CanEquip(itemId, slot.Id);
                if (result != GearResult.Done)
                {
                    return result;
                }

                item = Spec.FindItem(itemId);
            }

            var sheet = Stats.Clone();
            var sourceId = Spec.SourceIdOf(slot.Id);
            sheet.RemoveSource(sourceId);
            if (item != null)
            {
                foreach (var modifier in item.Modifiers)
                {
                    sheet.Apply(modifier.ToModifier(sourceId));
                }
            }

            preview = sheet;
            return GearResult.Done;
        }

        public GearResult TryUnequip(string slotId, out string removedItemId)
        {
            removedItemId = null;
            var slot = Spec.FindSlot(slotId);
            if (slot == null)
            {
                return GearResult.UnknownSlot;
            }

            removedItemId = ItemIn(slot.Id);
            if (removedItemId == null)
            {
                return GearResult.SlotEmpty;
            }

            Take(slot.Id);
            Changed?.Invoke();
            return GearResult.Done;
        }

        // 版が変わって付けられなくなった物で読み込みを止めないよう、置けなかった物を返して呼ぶ側に所持品へ戻させる。
        public IReadOnlyList<EquippedItem> Restore(IReadOnlyList<EquippedItem> saved)
        {
            if (saved == null)
            {
                throw new ArgumentNullException(nameof(saved));
            }

            foreach (var entry in saved)
            {
                if (entry == null)
                {
                    throw new ArgumentException(nameof(saved) + " must not contain null", nameof(saved));
                }
            }

            foreach (var slot in Spec.Slots)
            {
                Take(slot.Id);
            }

            var refused = new List<EquippedItem>();
            foreach (var entry in saved)
            {
                if (CanEquip(entry.ItemId, entry.SlotId) != GearResult.Done || _equipped.ContainsKey(entry.SlotId))
                {
                    refused.Add(entry);
                    continue;
                }

                Put(entry.SlotId, Spec.FindItem(entry.ItemId));
            }

            Changed?.Invoke();
            return refused;
        }

        private void Put(string slotId, GearItemSpec item)
        {
            Take(slotId);
            _equipped[slotId] = item.ItemId;
            var sourceId = Spec.SourceIdOf(slotId);
            foreach (var modifier in item.Modifiers)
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

        // 付けてから補正を乗せられないと気づくのでは遅いので、組み合わせを作るときに断る。
        private static void Check(GearSpec spec, StatSheetSpec stats)
        {
            foreach (var item in spec.Items)
            {
                foreach (var modifier in item.Modifiers)
                {
                    if (stats.Find(modifier.StatId) == null)
                    {
                        throw new ArgumentException("gear item " + item.ItemId + " changes the unknown stat '" + modifier.StatId + "'", nameof(spec));
                    }
                }
            }
        }
    }
}

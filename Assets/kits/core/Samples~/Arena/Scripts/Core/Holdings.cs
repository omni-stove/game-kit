using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core
{
    // 持っているパーツの写し。枠に着けていないパーツ (Carried) と枠に着けたパーツ (Equipped) に分け、Career の Inventory と Equipment の中身にそろえる。
    // 書き換えられない値にするのは、組み替えの途中の組をこれで持ち、決めるまで Career の所持を変えないため。
    // どの id がパーツの表にあるかは知らず、読み込み (HoldingsJson) と Career が Armory と照らす。
    public sealed class Holdings
    {
        // 定数配列を直接渡すと CA1861 になるので、欄に置く。Starter より前に置くのは、静的な欄が書いた順に作られるため。
        private static readonly string[] _starterCarried = { Armory.NimbleFrameId };

        private readonly HashSet<string> _owned = new HashSet<string>(StringComparer.Ordinal);

        public static readonly Holdings Empty = new Holdings(null, null);

        public static readonly Holdings Starter = new Holdings(
            _starterCarried,
            new[]
            {
                new EquippedItem(Armory.FrameSlotId, Armory.SturdyFrameId),
                new EquippedItem(Armory.LegsSlotId, Armory.SpringLegsId),
                new EquippedItem(Armory.GunSlotId, Armory.NeedleGunId),
                new EquippedItem(Armory.BombSlotId, Armory.LobBombId),
                new EquippedItem(Armory.PodSlotId, Armory.DrifterPodId),
            });

        // 同じパーツを 2 つ持たせないのは、勝ち抜き戦の報酬をもう一度勝っても増やさず、組み替えで同じパーツが 2 つの枠に入らないようにするため。
        // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
        public Holdings(IEnumerable<string> items, IEnumerable<EquippedItem> equipped)
        {
            var equippedList = new List<EquippedItem>();
            var slots = new HashSet<string>(StringComparer.Ordinal);
            if (equipped != null)
            {
                foreach (var entry in equipped)
                {
                    if (entry == null)
                    {
                        throw new ArgumentException("equipped must not contain null", nameof(equipped));
                    }

                    if (!slots.Add(entry.SlotId))
                    {
                        throw new ArgumentException("the " + entry.SlotId + " slot is filled twice", nameof(equipped));
                    }

                    if (!_owned.Add(entry.ItemId))
                    {
                        throw new ArgumentException("part '" + entry.ItemId + "' is equipped twice", nameof(equipped));
                    }

                    equippedList.Add(entry);
                }
            }

            var carried = new List<string>();
            if (items != null)
            {
                foreach (var item in items)
                {
                    var id = SpecGuard.LowercaseUuid(item, nameof(items));
                    if (!_owned.Add(id))
                    {
                        throw new ArgumentException("part '" + id + "' is owned more than once", nameof(items));
                    }

                    carried.Add(id);
                }
            }

            Carried = new ReadOnlyCollection<string>(carried);
            Equipped = new ReadOnlyCollection<EquippedItem>(equippedList);
        }

        // 枠に着けていないパーツ。
        public IReadOnlyList<string> Carried { get; }

        public IReadOnlyList<EquippedItem> Equipped { get; }

        public bool Owns(string itemId)
        {
            return itemId != null && _owned.Contains(itemId.Trim());
        }

        // 空の枠は null。
        public string ItemIn(string slotId)
        {
            foreach (var entry in Equipped)
            {
                if (string.Equals(entry.SlotId, slotId, StringComparison.Ordinal))
                {
                    return entry.ItemId;
                }
            }

            return null;
        }

        // 持っているパーツを足しても同じ所持を返す。手に入れる処理が、すでに持っているかを先に調べずに済むようにするため。
        public Holdings WithItem(string itemId)
        {
            if (Owns(itemId))
            {
                return this;
            }

            var carried = new List<string>(Carried) { itemId };
            return new Holdings(carried, Equipped);
        }

        // その枠で選べるパーツ。着けていないパーツと、その枠に着けているパーツを、パーツの表の並びで返す。ほかの枠に着けたパーツは外してからでないと選べない。
        public IReadOnlyList<string> ChoicesIn(Armory armory, string slotId)
        {
            if (armory == null)
            {
                throw new ArgumentNullException(nameof(armory));
            }

            var inSlot = ItemIn(slotId);
            var found = new List<string>();
            foreach (var itemId in armory.ItemsFor(slotId))
            {
                if (IndexOf(Carried, itemId) >= 0 || string.Equals(itemId, inSlot, StringComparison.Ordinal))
                {
                    found.Add(itemId);
                }
            }

            return found;
        }

        // 着けていないパーツを枠に着け、前に着けていたパーツを着けていない側へ戻す。枠に合うかは見ないので、呼ぶ側が ChoicesIn から選ぶ。
        public Holdings Equip(string slotId, string itemId)
        {
            var slot = SpecLists.Id(slotId, nameof(slotId));
            if (string.Equals(ItemIn(slot), itemId, StringComparison.Ordinal))
            {
                return this;
            }

            var at = IndexOf(Carried, itemId);
            if (at < 0)
            {
                throw new ArgumentException("part '" + itemId + "' is not carried", nameof(itemId));
            }

            var previous = ItemIn(slot);
            var carried = new List<string>(Carried);
            if (previous == null)
            {
                carried.RemoveAt(at);
            }
            else
            {
                // 戻すパーツを取り出したパーツの場所に置き、回すたびに着けていないパーツの並びが崩れないようにする。
                carried[at] = previous;
            }

            var equipped = new List<EquippedItem>(Equipped.Count + 1);
            var placed = false;
            foreach (var entry in Equipped)
            {
                if (string.Equals(entry.SlotId, slot, StringComparison.Ordinal))
                {
                    equipped.Add(new EquippedItem(slot, itemId));
                    placed = true;
                }
                else
                {
                    equipped.Add(entry);
                }
            }

            if (!placed)
            {
                equipped.Add(new EquippedItem(slot, itemId));
            }

            return new Holdings(carried, equipped);
        }

        // 枠で選べるパーツを表の並びで回す。替わらなかったら (選べるのが 1 つ以下なら) 同じ所持を返す。
        public Holdings Cycle(Armory armory, string slotId, int step)
        {
            var choices = ChoicesIn(armory, slotId);
            if (choices.Count == 0)
            {
                return this;
            }

            var current = IndexOf(choices, ItemIn(slotId));
            var next = choices[MenuFocus.Move(current, step, choices.Count)];
            return Equip(slotId, next);
        }

        // 同じパーツを同じ枠に着けているか。着けていないパーツの並びは比べない。
        public bool SameAs(Holdings other)
        {
            if (other == null || other._owned.Count != _owned.Count || other.Equipped.Count != Equipped.Count)
            {
                return false;
            }

            foreach (var id in _owned)
            {
                if (!other._owned.Contains(id))
                {
                    return false;
                }
            }

            foreach (var entry in Equipped)
            {
                if (!string.Equals(other.ItemIn(entry.SlotId), entry.ItemId, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }

        private static int IndexOf(IReadOnlyList<string> ids, string id)
        {
            for (var i = 0; i < ids.Count; i++)
            {
                if (string.Equals(ids[i], id, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}

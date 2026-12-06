using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    public sealed partial class MenuMode
    {
        public bool CanWear(string memberId, string gearId)
        {
            return Content.FindMember(memberId) != null && Content.FindGear(gearId) != null && Spec.CanWear(gearId, memberId);
        }

        // 店で買う前にも差を見せられるよう、持っているかとメニューが開いているかは問わない。gearId が null なら外したときの差を返す。
        public EquipResult PreviewEquip(string memberId, string slotId, string gearId, out IReadOnlyList<StatChange> changes)
        {
            changes = Array.Empty<StatChange>();
            var result = CheckEquip(memberId, slotId, gearId, out var member, out var slot);
            if (result != EquipResult.Done)
            {
                return result;
            }

            var current = member.Stats;
            var sheet = new StatSheet(current.Spec);
            foreach (var stat in current.Spec.Stats)
            {
                sheet.SetBaseValue(stat.Id, current.BaseValue(stat.Id));
            }

            foreach (var active in current.Modifiers)
            {
                sheet.Apply(active.Modifier);
            }

            var sourceId = member.Gear.Spec.SourceIdOf(slot.Id);
            sheet.RemoveSource(sourceId);
            if (gearId != null)
            {
                foreach (var modifier in Content.FindGear(gearId).Modifiers)
                {
                    sheet.Apply(modifier.ToModifier(sourceId));
                }
            }

            var list = new List<StatChange>(current.Spec.Stats.Count);
            foreach (var stat in current.Spec.Stats)
            {
                list.Add(new StatChange(stat.Id, current.Value(stat.Id), sheet.Value(stat.Id)));
            }

            changes = list.AsReadOnly();
            return EquipResult.Done;
        }

        // 付いていた物は所持品へ戻し、入りきらなければ何も変えずに断る。
        public EquipResult Equip(string memberId, string slotId, string gearId)
        {
            if (!IsOpen)
            {
                return EquipResult.NotOpen;
            }

            if (gearId == null)
            {
                return EquipResult.UnknownItem;
            }

            var result = CheckEquip(memberId, slotId, gearId, out var member, out var slot);
            if (result != EquipResult.Done)
            {
                return result;
            }

            var replaced = member.Gear.ItemIn(slot.Id);
            if (string.Equals(replaced, gearId, StringComparison.Ordinal))
            {
                return EquipResult.Done;
            }

            if (Game.Inventory.CountOf(gearId) < 1)
            {
                return EquipResult.NotOwned;
            }

            var taken = new[] { new ItemCount(gearId, 1) };
            var given = replaced == null ? Array.Empty<ItemCount>() : new[] { new ItemCount(replaced, 1) };
            if (!Game.Inventory.TryExchange(taken, given))
            {
                return EquipResult.NoRoom;
            }

            member.Gear.TryEquip(gearId, slot.Id, out _);
            return EquipResult.Done;
        }

        public EquipResult Unequip(string memberId, string slotId)
        {
            if (!IsOpen)
            {
                return EquipResult.NotOpen;
            }

            var member = Game.Party.Find(memberId);
            if (member == null)
            {
                return EquipResult.UnknownMember;
            }

            var slot = member.Gear.Spec.FindSlot(slotId);
            if (slot == null)
            {
                return EquipResult.UnknownSlot;
            }

            var itemId = member.Gear.ItemIn(slot.Id);
            if (itemId == null)
            {
                return EquipResult.SlotEmpty;
            }

            if (Game.Inventory.RoomFor(itemId) < 1)
            {
                return EquipResult.NoRoom;
            }

            member.Gear.TryUnequip(slot.Id, out _);
            Game.Inventory.Add(itemId, 1);
            return EquipResult.Done;
        }

        private EquipResult CheckEquip(string memberId, string slotId, string gearId, out PartyMember member, out GearSlotSpec slot)
        {
            slot = null;
            member = Game.Party.Find(memberId);
            if (member == null)
            {
                return EquipResult.UnknownMember;
            }

            slot = member.Gear.Spec.FindSlot(slotId);
            if (slot == null)
            {
                return EquipResult.UnknownSlot;
            }

            if (gearId == null)
            {
                return EquipResult.Done;
            }

            switch (member.Gear.CanEquip(gearId, slot.Id))
            {
                case GearResult.Done:
                    break;
                case GearResult.WrongKind:
                    return EquipResult.WrongKind;
                default:
                    return EquipResult.UnknownItem;
            }

            return Spec.CanWear(gearId, member.Id) ? EquipResult.Done : EquipResult.CannotWear;
        }
    }
}

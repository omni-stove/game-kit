using System;
using System.Collections.Generic;

namespace Rpg.Core
{
    public sealed partial class MenuMode
    {
        // 全体に効く道具は memberId を見ない。
        public ItemUseResult CanUseItem(string itemId, string memberId)
        {
            return CheckUse(itemId, memberId, out _, out _);
        }

        // 誰にも効かないときは道具を減らさずに NoEffect で断り、押し間違いで道具を失わないようにする。
        public ItemUseResult UseItem(string itemId, string memberId)
        {
            var result = CheckUse(itemId, memberId, out var spec, out var targets);
            if (result != ItemUseResult.Done)
            {
                return result;
            }

            Game.Inventory.Remove(itemId, 1);
            foreach (var member in targets)
            {
                Apply(spec, member);
            }

            return ItemUseResult.Done;
        }

        private ItemUseResult CheckUse(string itemId, string memberId, out FieldItemSpec spec, out List<PartyMember> targets)
        {
            targets = null;
            spec = null;
            if (!IsOpen)
            {
                return ItemUseResult.NotOpen;
            }

            spec = Spec.FindItem(itemId);
            if (spec == null)
            {
                return ItemUseResult.NotUsable;
            }

            if (Game.Inventory.CountOf(spec.ItemId) < 1)
            {
                return ItemUseResult.NotOwned;
            }

            targets = new List<PartyMember>();
            if (spec.Target == ItemTarget.All)
            {
                targets.AddRange(Game.Party.Members);
            }
            else
            {
                if (memberId == null)
                {
                    return ItemUseResult.NeedsTarget;
                }

                var member = Game.Party.Find(memberId);
                if (member == null)
                {
                    return ItemUseResult.UnknownMember;
                }

                targets.Add(member);
            }

            foreach (var member in targets)
            {
                if (Affects(spec, member))
                {
                    return ItemUseResult.Done;
                }
            }

            return ItemUseResult.NoEffect;
        }

        private bool Affects(FieldItemSpec spec, PartyMember member)
        {
            if (member.IsDown && !spec.Revives)
            {
                return false;
            }

            if ((spec.Hp > 0 && member.Hp < member.MaxHp) || (spec.Mp > 0 && member.Mp < member.MaxMp))
            {
                return true;
            }

            foreach (var kind in spec.Cures)
            {
                if (Ailments.Has(member.Id, kind))
                {
                    return true;
                }
            }

            return false;
        }

        private void Apply(FieldItemSpec spec, PartyMember member)
        {
            if (member.IsDown && !spec.Revives)
            {
                return;
            }

            foreach (var kind in spec.Cures)
            {
                Ailments.Cure(member.Id, kind);
            }

            if (spec.Hp > 0)
            {
                member.SetHp((int)Math.Min(int.MaxValue, (long)member.Hp + spec.Hp));
            }

            if (spec.Mp > 0)
            {
                member.SetMp((int)Math.Min(int.MaxValue, (long)member.Mp + spec.Mp));
            }
        }
    }
}

using System;
using GameKit.Core;

namespace Arena.Core
{
    // スロットごとの part id の組。空のスロットもそのまま持ち、足りないかは RobotStatsComposer が確かめる。
    // ここで断らないのは、組み替えの途中 (まだ選んでいないスロットがある) の組も画面が持てるようにするため。
    public sealed class Loadout
    {
        public Loadout(string frame = null, string legs = null, string gun = null, string bomb = null, string pod = null)
        {
            Frame = SpecGuard.ReferenceId(frame);
            Legs = SpecGuard.ReferenceId(legs);
            Gun = SpecGuard.ReferenceId(gun);
            Bomb = SpecGuard.ReferenceId(bomb);
            Pod = SpecGuard.ReferenceId(pod);
        }

        public string Frame { get; }

        public string Legs { get; }

        public string Gun { get; }

        public string Bomb { get; }

        public string Pod { get; }

        public string IdOf(PartSlot slot)
        {
            switch (slot)
            {
                case PartSlot.Frame:
                    return Frame;
                case PartSlot.Legs:
                    return Legs;
                case PartSlot.Gun:
                    return Gun;
                case PartSlot.Bomb:
                    return Bomb;
                case PartSlot.Pod:
                    return Pod;
                default:
                    throw new ArgumentOutOfRangeException(nameof(slot), slot, "is not a defined PartSlot");
            }
        }

        public Loadout With(PartSlot slot, string id)
        {
            return new Loadout(
                slot == PartSlot.Frame ? id : Frame,
                slot == PartSlot.Legs ? id : Legs,
                slot == PartSlot.Gun ? id : Gun,
                slot == PartSlot.Bomb ? id : Bomb,
                slot == PartSlot.Pod ? id : Pod);
        }
    }
}

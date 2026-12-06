using System;
using GameKit.Core;

namespace Arena.Core
{
    // パーツ 1 つ。名前と見た目は表示の文や型を持たず、キーの文字列 (nameKey・visualId) で引かせる。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class PartSpec
    {
        public PartSpec(PartSlot slot, string id, string nameKey = null, string visualId = null, StatModifiers modifiers = null, ShotPatternSpec shot = null)
        {
            Slot = SpecGuard.Defined(slot, nameof(slot));
            Id = SpecGuard.ReferenceId(id);
            if (Id.Length == 0)
            {
                throw new ArgumentException("id must not be empty", nameof(id));
            }

            NameKey = SpecGuard.NameKey(nameKey);
            VisualId = SpecGuard.ReferenceId(visualId);
            Modifiers = modifiers ?? StatModifiers.None;

            // 合成はフレームの補正から体力・重さ・ダウンしにくさだけを、脚の補正から動きだけを読む。読まれない補正を黙って捨てないよう断る。
            var stray = Slot == PartSlot.Frame ? Modifiers.TouchesLegsStats
                : Slot == PartSlot.Legs ? Modifiers.TouchesFrameStats
                : Modifiers.TouchesFrameStats || Modifiers.TouchesLegsStats;
            if (stray)
            {
                throw new ArgumentException(
                    "a " + PartSlots.NameOf(Slot) + " part cannot change the stats of another slot", nameof(modifiers));
            }

            if (PartSlots.Shoots(Slot) && shot == null)
            {
                throw new ArgumentNullException(nameof(shot), "a " + PartSlots.NameOf(Slot) + " part needs a shot");
            }

            if (!PartSlots.Shoots(Slot) && shot != null)
            {
                throw new ArgumentException("a " + PartSlots.NameOf(Slot) + " part does not shoot", nameof(shot));
            }

            Shot = shot;
        }

        public PartSlot Slot { get; }

        public string Id { get; }

        public string NameKey { get; }

        public string VisualId { get; }

        public StatModifiers Modifiers { get; }

        // gun・bomb・pod のパーツだけが持つ。frame・legs は null。
        public ShotPatternSpec Shot { get; }
    }
}

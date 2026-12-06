using System;

namespace GameKit.Core
{
    public static class LevelGrowth
    {
        // 補正でなく基礎の値へ足すのは、装備や強化の補正を外したときにレベルの伸びまで消えないようにするため。
        public static void Apply(LevelCurveSpec curve, StatSheet stats, int fromLevel, int toLevel)
        {
            if (curve == null)
            {
                throw new ArgumentNullException(nameof(curve));
            }

            if (stats == null)
            {
                throw new ArgumentNullException(nameof(stats));
            }

            Check(curve, stats.Spec);
            foreach (var growth in curve.Growth)
            {
                var gain = curve.GrowthBetween(growth.StatId, fromLevel, toLevel);
                if (gain != 0f)
                {
                    stats.SetBaseValue(growth.StatId, stats.BaseValue(growth.StatId) + gain);
                }
            }
        }

        // 一部のステータスだけ伸ばしてから止まらないよう、足し始める前に知らないステータスを断る。
        public static void Check(LevelCurveSpec curve, StatSheetSpec stats)
        {
            if (curve == null)
            {
                throw new ArgumentNullException(nameof(curve));
            }

            if (stats == null)
            {
                throw new ArgumentNullException(nameof(stats));
            }

            foreach (var growth in curve.Growth)
            {
                if (stats.Find(growth.StatId) == null)
                {
                    throw new ArgumentException("the level curve grows the unknown stat '" + growth.StatId + "'", nameof(stats));
                }
            }
        }
    }
}

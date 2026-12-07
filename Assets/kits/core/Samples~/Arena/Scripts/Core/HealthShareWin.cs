using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core
{
    // 時間切れの決着。陣営ごとに、機体の体力の割合 (今の体力 / 最大) を足した値がいちばん多い陣営の勝ちで、並べば引き分け。
    // 割合で比べるのは、最大の体力が多い機体が、より多く削られても残りの量だけで勝たないようにするため。
    // 倒れる前の決着は LastSideStandingWin に任せるので、ここは時間切れだけを見る。
    public sealed class HealthShareWin : IWinCondition
    {
        private readonly Side[] _sides;
        private readonly Health[] _healths;

        public HealthShareWin(IReadOnlyList<Side> sides, IReadOnlyList<Health> healths)
        {
            if (sides == null)
            {
                throw new ArgumentNullException(nameof(sides));
            }

            if (healths == null)
            {
                throw new ArgumentNullException(nameof(healths));
            }

            if (sides.Count != healths.Count)
            {
                throw new ArgumentException("every health needs its side", nameof(healths));
            }

            _sides = new Side[sides.Count];
            _healths = new Health[healths.Count];
            for (var i = 0; i < _sides.Length; i++)
            {
                _sides[i] = sides[i];
                _healths[i] = healths[i] ?? throw new ArgumentException("healths must not contain null", nameof(healths));
            }
        }

        public double? ScoreLimit => null;

        public ModeOutcome CheckStanding(ModeSession session) => ModeOutcome.Undecided;

        // 割り算の丸めで同じ割合を違うと見ないよう、陣営ごとの合計を分数のまま持ち、たすき掛けで比べる。
        public ModeOutcome CheckTimeUp(ModeSession session)
        {
            Side? best = null;
            var bestNumerator = BigInteger.Zero;
            var bestDenominator = BigInteger.One;
            var tied = false;
            foreach (var side in SidesInOrder())
            {
                SumOf(side, out var numerator, out var denominator);
                if (!best.HasValue)
                {
                    best = side;
                    bestNumerator = numerator;
                    bestDenominator = denominator;
                    continue;
                }

                var order = (numerator * bestDenominator).CompareTo(bestNumerator * denominator);
                if (order > 0)
                {
                    best = side;
                    bestNumerator = numerator;
                    bestDenominator = denominator;
                    tied = false;
                }
                else if (order == 0)
                {
                    tied = true;
                }
            }

            return !best.HasValue || tied ? ModeOutcome.Draw : ModeOutcome.Win(best.Value);
        }

        // 陣営の割合の合計。画面やログに出すための値で、勝敗は丸めの無い CheckTimeUp で決める。機体のいない陣営は 0。
        public double ShareOf(Side side)
        {
            SumOf(side, out var numerator, out var denominator);
            return (double)numerator / (double)denominator;
        }

        private List<Side> SidesInOrder()
        {
            var sides = new List<Side>();
            foreach (var side in _sides)
            {
                if (!sides.Contains(side))
                {
                    sides.Add(side);
                }
            }

            sides.Sort();
            return sides;
        }

        private void SumOf(Side side, out BigInteger numerator, out BigInteger denominator)
        {
            numerator = BigInteger.Zero;
            denominator = BigInteger.One;
            for (var i = 0; i < _sides.Length; i++)
            {
                if (_sides[i] != side)
                {
                    continue;
                }

                var health = _healths[i];
                numerator = (numerator * health.Max) + (Math.Max(0, health.Current) * denominator);
                denominator *= health.Max;
            }
        }
    }
}

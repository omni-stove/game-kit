using System;
using GameKit.Core;

namespace Arena.Core
{
    // 1 対 1 の決着。体力が 0 になった側の負けで、両方なら引き分け。時間切れでは体力の割合 (今の体力 / 最大) が多い側の勝ちで、同じなら引き分け。
    // 割合で比べるのは、最大の体力が多い機体が、より多く削られても残りの量だけで勝たないようにするため。
    public sealed class DuelWin : IWinCondition
    {
        private readonly Side _firstSide;
        private readonly Health _first;
        private readonly Side _secondSide;
        private readonly Health _second;

        public DuelWin(Side firstSide, Health first, Side secondSide, Health second)
        {
            if (firstSide == secondSide)
            {
                throw new ArgumentException("the two sides must differ", nameof(secondSide));
            }

            _firstSide = firstSide;
            _first = first ?? throw new ArgumentNullException(nameof(first));
            _secondSide = secondSide;
            _second = second ?? throw new ArgumentNullException(nameof(second));
        }

        public double? ScoreLimit => null;

        public ModeOutcome CheckStanding(ModeSession session)
        {
            if (_first.IsDead && _second.IsDead)
            {
                return ModeOutcome.Draw;
            }

            if (_first.IsDead)
            {
                return ModeOutcome.Win(_secondSide);
            }

            if (_second.IsDead)
            {
                return ModeOutcome.Win(_firstSide);
            }

            return ModeOutcome.Undecided;
        }

        // 割り算の丸めで同じ割合を違うと見ないよう、たすき掛けの整数で比べる。
        public ModeOutcome CheckTimeUp(ModeSession session)
        {
            var first = (long)_first.Current * _second.Max;
            var second = (long)_second.Current * _first.Max;
            if (first > second)
            {
                return ModeOutcome.Win(_firstSide);
            }

            if (second > first)
            {
                return ModeOutcome.Win(_secondSide);
            }

            return ModeOutcome.Draw;
        }
    }
}

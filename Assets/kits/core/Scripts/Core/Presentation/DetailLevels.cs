using System;

namespace GameKit.Core
{
    // カメラからの距離と前の段から、次に見せる段を決める。
    // 段は近い順に 0, 1, ... と並び、描かない距離を持つときはその先に「描かない」を 1 つ置いて、同じ境目の規則で行き来させる。
    public static class DetailLevels
    {
        // 前の段から遠い側へは境目 + Hysteresis に届いたときに、近い側へは境目 - Hysteresis より近づいたときに移る。
        // 前の段が Unknown なら幅を効かせず、距離だけで決める。距離が NaN なら前の段のまま (無ければ最も細かい段) にする。
        public static DetailStep Next(DetailSpec spec, float distance, DetailStep previous)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            var last = LastState(spec);
            if (float.IsNaN(distance))
            {
                return StepOf(spec, previous.Known ? StateOf(spec, previous) : 0);
            }

            distance = Math.Max(distance, 0f);
            int state;
            if (!previous.Known)
            {
                state = 0;
                while (state < last && distance >= Boundary(spec, state))
                {
                    state++;
                }

                return StepOf(spec, state);
            }

            var margin = spec.Hysteresis;
            state = StateOf(spec, previous);
            while (state < last && distance >= Boundary(spec, state) + margin)
            {
                state++;
            }

            while (state > 0 && distance < Boundary(spec, state - 1) - margin)
            {
                state--;
            }

            return StepOf(spec, state);
        }

        private static int LastState(DetailSpec spec)
        {
            return spec.Culls ? spec.LevelCount : spec.LevelCount - 1;
        }

        // 段 state と段 state + 1 の境目の距離。最後の段の先は描かない距離。
        private static float Boundary(DetailSpec spec, int state)
        {
            var levels = spec.LevelDistances;
            return state < levels.Count ? levels[state] : spec.CullDistance;
        }

        // 調整値が替わって前の段が今の段の数を越えたときは、最も粗い段に寄せる。
        private static int StateOf(DetailSpec spec, DetailStep step)
        {
            if (!step.Visible && spec.Culls)
            {
                return spec.LevelCount;
            }

            return Math.Min(step.Level, spec.LevelCount - 1);
        }

        private static DetailStep StepOf(DetailSpec spec, int state)
        {
            return state >= spec.LevelCount ? new DetailStep(spec.LevelCount - 1, false) : new DetailStep(state, true);
        }
    }
}

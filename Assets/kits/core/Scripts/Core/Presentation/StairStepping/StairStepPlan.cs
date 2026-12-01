using System;
using System.Numerics;

namespace GameKit.Core
{
    public readonly struct StairStepPlan
    {
        public StairStepPlan(Vector3 lift, Vector3 landing, float animationSpeedScale, bool adjusted, float arcClearance)
        {
            if (!(animationSpeedScale > 0f) || float.IsInfinity(animationSpeedScale))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(animationSpeedScale), animationSpeedScale, nameof(animationSpeedScale) + " must be positive and finite");
            }

            Lift = lift;
            Landing = landing;
            AnimationSpeedScale = animationSpeedScale;
            Adjusted = adjusted;
            ApexHeight = Math.Max(lift.Y, landing.Y) + SpecGuard.PositiveFinite(arcClearance, nameof(arcClearance));
        }

        public Vector3 Lift { get; }

        public Vector3 Landing { get; }

        // 寄せた後の歩幅 ÷ 予測した歩幅を上限・下限で止めたもの。遊脚の間のアニメーションの速さに掛ける。
        public float AnimationSpeedScale { get; }

        // 段の縁を避けて着地点を動かしたか。
        public bool Adjusted { get; }

        public float ApexHeight { get; }

        // 頂点の時刻を真ん中に固定しないのは、上りで蹴上げの手前まで足を上げきり、下りで上げた側の縁を早く越えるため。
        public float ApexProgress
        {
            get
            {
                var rise = Math.Sqrt(ApexHeight - (double)Lift.Y);
                var fall = Math.Sqrt(ApexHeight - (double)Landing.Y);
                return (float)(rise / (rise + fall));
            }
        }

        // progress は遊脚の進み (上げた時 0、着いた時 1)。
        public Vector3 PositionAt(float progress)
        {
            if (float.IsNaN(progress))
            {
                throw new ArgumentOutOfRangeException(nameof(progress), progress, nameof(progress) + " must not be NaN");
            }

            var t = Math.Min(Math.Max(progress, 0f), 1f);

            // 上げた位置・頂点・着地点を通り、頂点で傾きが 0 になる放物線。
            var rise = Math.Sqrt(ApexHeight - (double)Lift.Y);
            var fall = Math.Sqrt(ApexHeight - (double)Landing.Y);
            var apexT = rise / (rise + fall);
            var curvature = (rise + fall) * (rise + fall);
            var fromApex = t - apexT;
            var y = ApexHeight - (curvature * fromApex * fromApex);

            return new Vector3(
                Lift.X + ((Landing.X - Lift.X) * t),
                (float)y,
                Lift.Z + ((Landing.Z - Lift.Z) * t));
        }
    }
}

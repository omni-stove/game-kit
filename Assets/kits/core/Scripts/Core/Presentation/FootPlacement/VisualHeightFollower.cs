using System;

namespace GameKit.Core
{
    // 当たり判定の体は段を 1 フレームで跳び上がる (stepOffset) ので、見た目のリグの高さだけをこれで遅らせて追わせる。
    public sealed class VisualHeightFollower
    {
        private readonly FootPlacementSpec _spec;

        public VisualHeightFollower(FootPlacementSpec spec)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public bool HasHeight { get; private set; }

        public float Height { get; private set; }

        public float BodyHeight { get; private set; }

        public float Offset => HasHeight ? Height - BodyHeight : 0f;

        public float Step(float bodyHeight, bool grounded, float deltaSeconds)
        {
            RequireFinite(bodyHeight, nameof(bodyHeight));
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));

            BodyHeight = bodyHeight;
            if (!HasHeight || !grounded || Math.Abs(bodyHeight - Height) > _spec.SnapHeightDifference)
            {
                SnapTo(bodyHeight);
                return Height;
            }

            // 1 - speed*dt の線形の寄せはフレームの長さで曲線が変わり、長いフレームでは行き過ぎるので指数で縮める。
            var remaining = (float)Math.Exp(-_spec.HeightFollowSpeed * deltaSeconds);
            Height = bodyHeight + (Height - bodyHeight) * remaining;
            return Height;
        }

        public void SnapTo(float height)
        {
            RequireFinite(height, nameof(height));
            Height = height;
            BodyHeight = height;
            HasHeight = true;
        }

        public void Clear()
        {
            HasHeight = false;
            Height = 0f;
            BodyHeight = 0f;
        }

        private static void RequireFinite(float value, string paramName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be finite");
            }
        }
    }
}

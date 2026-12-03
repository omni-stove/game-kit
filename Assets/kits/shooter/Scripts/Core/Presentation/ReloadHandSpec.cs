using System;

namespace Shooter.Core
{
    public sealed class ReloadHandSpec
    {
        public const float DefaultMagazineAt = 0.2f;
        public const float DefaultHipAt = 0.45f;
        public const float DefaultMagazineReturnAt = 0.75f;
        public const float DefaultRoundHipAt = 0.35f;
        public const float DefaultRoundMagazineAt = 0.75f;
        public const float DefaultReturnSeconds = 0.15f;

        public static readonly ReloadHandSpec Default = new ReloadHandSpec();

        public ReloadHandSpec(
            float magazineAt = DefaultMagazineAt,
            float hipAt = DefaultHipAt,
            float magazineReturnAt = DefaultMagazineReturnAt,
            float roundHipAt = DefaultRoundHipAt,
            float roundMagazineAt = DefaultRoundMagazineAt,
            float returnSeconds = DefaultReturnSeconds)
        {
            // 区切りが 0 や 1 に重なると、その区間の長さが 0 になって手が 1 フレームで跳ぶので、端は開いたまま受ける。
            MagazineAt = Between(magazineAt, 0f, 1f, nameof(magazineAt));
            HipAt = Between(hipAt, MagazineAt, 1f, nameof(hipAt));
            MagazineReturnAt = Between(magazineReturnAt, HipAt, 1f, nameof(magazineReturnAt));
            RoundHipAt = Between(roundHipAt, 0f, 1f, nameof(roundHipAt));
            RoundMagazineAt = Between(roundMagazineAt, RoundHipAt, 1f, nameof(roundMagazineAt));
            if (!(returnSeconds >= 0f) || float.IsInfinity(returnSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(returnSeconds), returnSeconds, "returnSeconds must be a non-negative finite number");
            }

            ReturnSeconds = returnSeconds;
        }

        public float MagazineAt { get; }

        public float HipAt { get; }

        public float MagazineReturnAt { get; }

        public float RoundHipAt { get; }

        public float RoundMagazineAt { get; }

        public float ReturnSeconds { get; }

        private static float Between(float value, float lowExclusive, float highExclusive, string name)
        {
            if (!(value > lowExclusive) || !(value < highExclusive))
            {
                throw new ArgumentOutOfRangeException(name, value, $"{name} must be within ({lowExclusive}, {highExclusive})");
            }

            return value;
        }
    }
}

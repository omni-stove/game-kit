using GameKit.Core;

namespace Arena.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class Spec
    {
        public const float DefaultGravity = 25f;
        public const float DefaultLockOnSeconds = 0.2f;
        public const float DefaultLockOnConeDegrees = 60f;
        public const float DefaultLockOnRange = 80f;
        public const float DefaultCameraDistance = 7f;
        public const float DefaultCameraHeight = 3f;
        public const float DefaultDownMax = 100f;
        public const float DefaultDownDecayPerSecond = 25f;
        public const float DefaultDownedSeconds = 1.5f;
        public const float DefaultGetUpInvulnerableSeconds = 1f;
        public const float DefaultTimeLimitSeconds = 180f;

        public static readonly LockOnSettings DefaultLockOn = new LockOnSettings(DefaultLockOnSeconds, DefaultLockOnConeDegrees, DefaultLockOnRange);

        public static readonly Spec Default = new Spec();

        public Spec(
            float gravity = DefaultGravity,
            LockOnSettings lockOn = null,
            float cameraDistance = DefaultCameraDistance,
            float cameraHeight = DefaultCameraHeight,
            float downMax = DefaultDownMax,
            float downDecayPerSecond = DefaultDownDecayPerSecond,
            float downedSeconds = DefaultDownedSeconds,
            float getUpInvulnerableSeconds = DefaultGetUpInvulnerableSeconds,
            float timeLimitSeconds = DefaultTimeLimitSeconds,
            BodyStats baseStats = null)
        {
            Gravity = SpecGuard.PositiveFinite(gravity, nameof(gravity));
            LockOn = lockOn ?? DefaultLockOn;
            CameraDistance = SpecGuard.PositiveFinite(cameraDistance, nameof(cameraDistance));
            CameraHeight = SpecGuard.NonNegativeFinite(cameraHeight, nameof(cameraHeight));
            DownMax = SpecGuard.PositiveFinite(downMax, nameof(downMax));
            DownDecayPerSecond = SpecGuard.NonNegativeFinite(downDecayPerSecond, nameof(downDecayPerSecond));
            DownedSeconds = SpecGuard.NonNegativeFinite(downedSeconds, nameof(downedSeconds));
            GetUpInvulnerableSeconds = SpecGuard.NonNegativeFinite(getUpInvulnerableSeconds, nameof(getUpInvulnerableSeconds));
            TimeLimitSeconds = SpecGuard.PositiveFinite(timeLimitSeconds, nameof(timeLimitSeconds));
            BaseStats = baseStats ?? BodyStats.Default;
        }

        public float Gravity { get; }

        public LockOnSettings LockOn { get; }

        // カメラを機体の後ろへ離す距離。
        public float CameraDistance { get; }

        // カメラを機体の足元から上げる高さ。
        public float CameraHeight { get; }

        // ダウン値がこの値に届くと転ぶ。
        public float DownMax { get; }

        public float DownDecayPerSecond { get; }

        // 転んでから起き上がるまでの秒数。
        public float DownedSeconds { get; }

        public float GetUpInvulnerableSeconds { get; }

        public float TimeLimitSeconds { get; }

        // パーツの補正を足す前の機体の能力。
        public BodyStats BaseStats { get; }
    }
}

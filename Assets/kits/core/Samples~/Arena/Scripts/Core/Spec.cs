using System;
using GameKit.Core;
using GameKit.World;

namespace GameKit.Samples.Arena.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class Spec
    {
        public const float DefaultGravity = AerialMoverSpec.DefaultGravity;
        public const float DefaultLockOnSeconds = AerialMoverSpec.DefaultLockOnSeconds;
        public const float DefaultLockOnConeDegrees = AerialMoverSpec.DefaultLockOnConeDegrees;
        public const float DefaultLockOnRange = AerialMoverSpec.DefaultLockOnRange;
        public const float DefaultCameraDistance = 7f;
        public const float DefaultCameraHeight = 3f;
        public const float DefaultDownMax = DownMeterSpec.DefaultDownMax;
        public const float DefaultDownDecayPerSecond = DownMeterSpec.DefaultDecayPerSecond;
        public const float DefaultDownedSeconds = DownMeterSpec.DefaultDownedSeconds;
        public const float DefaultGetUpInvulnerableSeconds = DownMeterSpec.DefaultGetUpInvulnerableSeconds;
        public const float DefaultTimeLimitSeconds = 180f;
        public const float DefaultRobotRadius = AerialMoverSpec.DefaultRadius;
        public const float DefaultRobotHeight = AerialMoverSpec.DefaultHeight;
        public const float DefaultAirDashSeconds = AerialMoverSpec.DefaultAirDashSeconds;
        public const float DefaultCameraFitMargin = 0.8f;
        public const FriendlyFire DefaultFriendlyFire = FriendlyFire.Off;

        public static readonly LockOnSettings DefaultLockOn = AerialMoverSpec.DefaultLockOn;

        public static readonly HealthBarSpec DefaultHealthBar = HealthBarSpec.Default;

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
            StatSheetSpec baseStats = null,
            float robotRadius = DefaultRobotRadius,
            float robotHeight = DefaultRobotHeight,
            float airDashSeconds = DefaultAirDashSeconds,
            float cameraFitMargin = DefaultCameraFitMargin,
            HealthBarSpec healthBar = null,
            FriendlyFire friendlyFire = DefaultFriendlyFire)
        {
            Gravity = SpecGuard.PositiveFinite(gravity, nameof(gravity));
            LockOn = lockOn ?? DefaultLockOn;
            CameraDistance = SpecGuard.PositiveFinite(cameraDistance, nameof(cameraDistance));
            CameraHeight = SpecGuard.NonNegativeFinite(cameraHeight, nameof(cameraHeight));
            DownMax = SpecGuard.PositiveFinite(downMax, nameof(downMax));
            DownDecayPerSecond = SpecGuard.NonNegativeFinite(downDecayPerSecond, nameof(downDecayPerSecond));
            DownedSeconds = SpecGuard.NonNegativeFinite(downedSeconds, nameof(downedSeconds));
            GetUpInvulnerableSeconds = SpecGuard.NonNegativeFinite(getUpInvulnerableSeconds, nameof(getUpInvulnerableSeconds));
            Down = new DownMeterSpec(DownMax, DownDecayPerSecond, DownedSeconds, GetUpInvulnerableSeconds);
            TimeLimitSeconds = SpecGuard.PositiveFinite(timeLimitSeconds, nameof(timeLimitSeconds));
            BaseStats = baseStats ?? ArenaStats.DefaultBaseStats;
            var statsProblem = ArenaStats.ProblemOf(BaseStats);
            if (statsProblem != null)
            {
                throw new ArgumentException(statsProblem, nameof(baseStats));
            }
            RobotRadius = SpecGuard.PositiveFinite(robotRadius, nameof(robotRadius));
            RobotHeight = SpecGuard.PositiveFinite(robotHeight, nameof(robotHeight));

            // 高さが直径より低いと、当たりの球が足元より下へはみ出して床に埋まる。
            if (robotHeight < robotRadius * 2f)
            {
                throw new ArgumentOutOfRangeException(nameof(robotHeight), robotHeight, "robotHeight must be at least twice robotRadius");
            }

            AirDashSeconds = SpecGuard.NonNegativeFinite(airDashSeconds, nameof(airDashSeconds));

            // AerialMoverSpec に調べさせきらずここでも調べるのは、断った引数名を tuning.json の項目名 (robotRadius など) にそろえるため。
            Mover = new AerialMoverSpec(Gravity, AirDashSeconds, RobotRadius, RobotHeight, LockOn);
            CameraFitMargin = SpecGuard.PositiveFinite(cameraFitMargin, nameof(cameraFitMargin));
            if (cameraFitMargin > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(cameraFitMargin), cameraFitMargin, "cameraFitMargin must be at most 1");
            }

            HealthBar = healthBar ?? DefaultHealthBar;
            if (!Enum.IsDefined(typeof(FriendlyFire), friendlyFire))
            {
                throw new ArgumentOutOfRangeException(nameof(friendlyFire), friendlyFire, "friendlyFire is not a valid FriendlyFire");
            }

            FriendlyFire = friendlyFire;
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

        public DownMeterSpec Down { get; }

        public float TimeLimitSeconds { get; }

        // パーツの補正を乗せる前の機体の能力。どの枠のパーツの補正も、ここにあるステータスを変えられる。
        public StatSheetSpec BaseStats { get; }

        // 機体の当たりのカプセル。足元を Position とする。
        public float RobotRadius { get; }

        public float RobotHeight { get; }

        // 空中ダッシュ 1 回が続く秒数。その間は重力を受けない。
        public float AirDashSeconds { get; }

        // 重力・空中ダッシュの秒数・機体の大きさ・ロックオンを、Robot の AerialMover に渡す形にまとめたもの。
        public AerialMoverSpec Mover { get; }

        // 2 機を画面に収めるとき、画面の端から内側に残す割合。1 なら端ちょうどまで入れる。
        public float CameraFitMargin { get; }

        // 機体の頭の上に浮かべる仮の体力バーの寸法と、頭との隙間。
        public HealthBarSpec HealthBar { get; }

        // 味方の弾が味方に当たるか。Off なら抜け、On なら当たり、Reflect なら撃った側が受ける。
        public FriendlyFire FriendlyFire { get; }
    }
}

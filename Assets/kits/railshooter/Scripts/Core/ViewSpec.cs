using GameKit.Core;

namespace RailShooter.Core
{
    // 画面で回すときの値。進める刻み、自機を後ろから追うカメラ、進んでいるのが見えるよう道筋の下に並べる道しるべ。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class ViewSpec
    {
        public const int DefaultStepsPerSecond = 60;
        public const int DefaultMaxStepsPerFrame = 8;
        public const float DefaultCameraDistance = 10f;
        public const float DefaultCameraHeight = 2.5f;
        public const float DefaultCameraLookAhead = 30f;
        public const float DefaultCameraFollow = 0.6f;
        public const float DefaultCameraTiltDegrees = 15f;
        public const float DefaultCameraTiltSeconds = 0.25f;
        public const float DefaultGuideSpacing = 12f;
        public const float DefaultGuideDrop = 8f;
        public const float DefaultMouseAimSensitivity = 1f / 60f;
        public const float DefaultLockMarkMargin = 1.3f;
        public const float DefaultAimSize = 1.6f;
        public const float DefaultRollTurns = 1f;

        public ViewSpec(
            int stepsPerSecond = DefaultStepsPerSecond,
            int maxStepsPerFrame = DefaultMaxStepsPerFrame,
            float cameraDistance = DefaultCameraDistance,
            float cameraHeight = DefaultCameraHeight,
            float cameraLookAhead = DefaultCameraLookAhead,
            float cameraFollow = DefaultCameraFollow,
            float cameraTiltDegrees = DefaultCameraTiltDegrees,
            float cameraTiltSeconds = DefaultCameraTiltSeconds,
            float guideSpacing = DefaultGuideSpacing,
            float guideDrop = DefaultGuideDrop,
            float mouseAimSensitivity = DefaultMouseAimSensitivity,
            float lockMarkMargin = DefaultLockMarkMargin,
            float aimSize = DefaultAimSize,
            float rollTurns = DefaultRollTurns)
        {
            StepsPerSecond = SpecGuard.AtLeast(stepsPerSecond, 1, nameof(stepsPerSecond));
            MaxStepsPerFrame = SpecGuard.AtLeast(maxStepsPerFrame, 1, nameof(maxStepsPerFrame));
            CameraDistance = SpecGuard.PositiveFinite(cameraDistance, nameof(cameraDistance));
            CameraHeight = SpecGuard.NonNegativeFinite(cameraHeight, nameof(cameraHeight));
            CameraLookAhead = SpecGuard.PositiveFinite(cameraLookAhead, nameof(cameraLookAhead));
            CameraFollow = SpecGuard.Fraction(cameraFollow, nameof(cameraFollow));
            CameraTiltDegrees = SpecGuard.Angle(cameraTiltDegrees, nameof(cameraTiltDegrees));
            CameraTiltSeconds = SpecGuard.NonNegativeFinite(cameraTiltSeconds, nameof(cameraTiltSeconds));
            GuideSpacing = SpecGuard.PositiveFinite(guideSpacing, nameof(guideSpacing));
            GuideDrop = SpecGuard.NonNegativeFinite(guideDrop, nameof(guideDrop));
            MouseAimSensitivity = SpecGuard.NonNegativeFinite(mouseAimSensitivity, nameof(mouseAimSensitivity));
            LockMarkMargin = SpecGuard.PositiveFinite(lockMarkMargin, nameof(lockMarkMargin));
            AimSize = SpecGuard.PositiveFinite(aimSize, nameof(aimSize));
            RollTurns = SpecGuard.NonNegativeFinite(rollTurns, nameof(rollTurns));
        }

        public static ViewSpec Default { get; } = new ViewSpec();

        public int StepsPerSecond { get; }

        public int MaxStepsPerFrame { get; }

        // 道筋の向きで、自機の後ろへ離れる距離。
        public float CameraDistance { get; }

        public float CameraHeight { get; }

        // 自機からどれだけ前を見るか。
        public float CameraLookAhead { get; }

        // 自機の横と縦の位置に、カメラがついて行く割合。0 なら道筋の真後ろから動かず、1 なら自機の真後ろにつく。
        public float CameraFollow { get; }

        // 自機が横へ全速で動いているときに、カメラが傾く角度。
        public float CameraTiltDegrees { get; }

        // 傾きが自機の動きに追いつくまでの遅れ (時定数)。0 なら遅れずに傾く。
        public float CameraTiltSeconds { get; }

        public float GuideSpacing { get; }

        public float GuideDrop { get; }

        // マウスで照準を動かすときの、1 画素あたりの照準の動く量。0 ならマウスで照準が動かない。
        // 刻みの数から導かないのは、刻みを細かくしても照準の手応えを変えないため。
        public float MouseAimSensitivity { get; }

        // ロックオンの印を敵の当たりの半径の何倍に描くか。1 より大きくし、敵の形に隠れないようにする。
        public float LockMarkMargin { get; }

        // 仮の照準の枠の一辺の長さ。差し替えた照準のプレハブは伸ばさない。
        public float AimSize { get; }

        // 横転の 1 回の間に、自機の見た目が回る回数。0 なら回らない。
        public float RollTurns { get; }
    }
}

using System;
using GameKit.Core;

namespace Brawler.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    // 重力と踏み切りの速さを直に書かせず高さと時間から出すのは、調整する人が「どれだけ高く・どれだけの間で」跳ぶかで考えるため。
    public sealed class Tuning
    {
        public const int DefaultStepsPerSecond = 60;
        public const float DefaultWalkSpeed = 3f;
        public const float DefaultDepthSpeed = 1.8f;
        public const float DefaultRunSpeed = 6f;
        public const float DefaultJumpHeight = 1.8f;
        public const float DefaultJumpApexSeconds = 0.35f;
        public const float DefaultGrabRange = 0.9f;
        public const float DefaultLaneDepth = 3f;
        public const float DefaultHitDepth = 0.45f;
        public const float DefaultBodyWidth = 0.6f;
        public const float DefaultBodyHeight = 1.7f;
        public const int DefaultMaxHealth = 100;
        public const int DefaultDownFrames = 48;
        public const int DefaultGetUpFrames = 30;

        // 止まった後の長いフレームで追いつこうとして、さらに重くなり続けるのを防ぐ上限。
        public const int DefaultMaxStepsPerFrame = 5;

        public static readonly Tuning Default = new Tuning();

        public Tuning(
            int stepsPerSecond = DefaultStepsPerSecond,
            float walkSpeed = DefaultWalkSpeed,
            float depthSpeed = DefaultDepthSpeed,
            float runSpeed = DefaultRunSpeed,
            float jumpHeight = DefaultJumpHeight,
            float jumpApexSeconds = DefaultJumpApexSeconds,
            float grabRange = DefaultGrabRange,
            float laneDepth = DefaultLaneDepth,
            float hitDepth = DefaultHitDepth,
            float bodyWidth = DefaultBodyWidth,
            float bodyHeight = DefaultBodyHeight,
            int maxHealth = DefaultMaxHealth,
            int downFrames = DefaultDownFrames,
            int getUpFrames = DefaultGetUpFrames,
            int maxStepsPerFrame = DefaultMaxStepsPerFrame)
        {
            MaxStepsPerFrame = SpecGuard.AtLeast(maxStepsPerFrame, 1, nameof(maxStepsPerFrame));
            StepsPerSecond = SpecGuard.AtLeast(stepsPerSecond, 1, nameof(stepsPerSecond));
            WalkSpeed = SpecGuard.PositiveFinite(walkSpeed, nameof(walkSpeed));
            DepthSpeed = SpecGuard.PositiveFinite(depthSpeed, nameof(depthSpeed));
            RunSpeed = SpecGuard.PositiveFinite(runSpeed, nameof(runSpeed));
            JumpHeight = SpecGuard.PositiveFinite(jumpHeight, nameof(jumpHeight));
            JumpApexSeconds = SpecGuard.PositiveFinite(jumpApexSeconds, nameof(jumpApexSeconds));
            GrabRange = SpecGuard.PositiveFinite(grabRange, nameof(grabRange));
            LaneDepth = SpecGuard.NonNegativeFinite(laneDepth, nameof(laneDepth));
            HitDepth = SpecGuard.NonNegativeFinite(hitDepth, nameof(hitDepth));
            BodyWidth = SpecGuard.PositiveFinite(bodyWidth, nameof(bodyWidth));
            BodyHeight = SpecGuard.PositiveFinite(bodyHeight, nameof(bodyHeight));
            MaxHealth = SpecGuard.AtLeast(maxHealth, 1, nameof(maxHealth));
            DownFrames = SpecGuard.AtLeast(downFrames, 1, nameof(downFrames));
            GetUpFrames = SpecGuard.AtLeast(getUpFrames, 1, nameof(getUpFrames));
        }

        public int StepsPerSecond { get; }

        public int MaxStepsPerFrame { get; }

        public float StepSeconds => 1f / StepsPerSecond;

        public float WalkSpeed { get; }

        public float DepthSpeed { get; }

        public float RunSpeed { get; }

        public float JumpHeight { get; }

        public float JumpApexSeconds { get; }

        public float Gravity => 2f * JumpHeight / (JumpApexSeconds * JumpApexSeconds);

        public float JumpSpeed => 2f * JumpHeight / JumpApexSeconds;

        public float GrabRange { get; }

        public float LaneDepth { get; }

        public float HitDepth { get; }

        public float BodyWidth { get; }

        public float BodyHeight { get; }

        public int MaxHealth { get; }

        public int DownFrames { get; }

        public int GetUpFrames { get; }

        public bool WithinHitDepth(float z1, float z2)
        {
            return Math.Abs(z1 - z2) <= HitDepth;
        }

        public float ClampToLane(float z)
        {
            return Math.Min(Math.Max(z, 0f), LaneDepth);
        }

        public int FramesOf(float seconds)
        {
            return (int)Math.Ceiling(seconds * StepsPerSecond);
        }
    }
}

using System;
using GameKit.Core;
using GameKit.World;

namespace Brawler.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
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

        // Default より先に置くのは、静的な値は書いた順に作られ、Default を作るときに要るため。
        public static readonly JumpArc DefaultJump = new JumpArc(DefaultJumpHeight, DefaultJumpApexSeconds);

        public static readonly Tuning Default = new Tuning();

        public Tuning(
            int stepsPerSecond = DefaultStepsPerSecond,
            float walkSpeed = DefaultWalkSpeed,
            float depthSpeed = DefaultDepthSpeed,
            float runSpeed = DefaultRunSpeed,
            JumpArc jump = null,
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
            Jump = jump ?? DefaultJump;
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

        // 跳んだときの最高点の高さと、そこへ着くまでの秒数。重力と踏み切りの速さはここから決まる。
        public JumpArc Jump { get; }

        public float JumpHeight => Jump.JumpHeight;

        public float JumpApexSeconds => Jump.JumpApexSeconds;

        public float Gravity => Jump.Gravity;

        public float JumpSpeed => Jump.JumpSpeed;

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

        // 足元 (x, y) に立つ体の当たり。横 (x) と高さ (y) だけを持ち、奥行きは WithinHitDepth で比べる。
        public Aabb2 BodyBox(float x, float y)
        {
            return Aabb2.FromFeet(new System.Numerics.Vector2(x, y), BodyWidth, BodyHeight);
        }

        public float ClampToLane(float z)
        {
            return Math.Min(Math.Max(z, 0f), LaneDepth);
        }

        // 0 秒を FixedStep.TicksFor に渡さないのは、0 秒でも 1 刻みになり、止めない設定ができなくなるため。
        public int FramesOf(float seconds)
        {
            return seconds > 0f ? FixedStep.TicksFor(seconds, StepsPerSecond) : 0;
        }
    }
}

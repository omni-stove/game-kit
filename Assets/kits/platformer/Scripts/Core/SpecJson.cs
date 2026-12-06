using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Platformer.Core
{
    public static class SpecJson
    {
        public const string StepsPerSecondItem = "stepsPerSecond";
        public const string MaxStepsPerFrameItem = "maxStepsPerFrame";
        public const string BodyWidthItem = "bodyWidth";
        public const string BodyHeightItem = "bodyHeight";
        public const string RunSpeedItem = "runSpeed";
        public const string GroundAccelerationItem = "groundAcceleration";
        public const string GroundDecelerationItem = "groundDeceleration";
        public const string AirControlItem = "airControl";
        public const string JumpHeightItem = "jumpHeight";
        public const string JumpApexSecondsItem = "jumpApexSeconds";
        public const string JumpCutFactorItem = "jumpCutFactor";
        public const string MaxFallSpeedItem = "maxFallSpeed";
        public const string CoyoteSecondsItem = "coyoteSeconds";
        public const string JumpBufferSecondsItem = "jumpBufferSeconds";
        public const string WallSlideSpeedItem = "wallSlideSpeed";
        public const string WallJumpHeightItem = "wallJumpHeight";
        public const string WallJumpSpeedItem = "wallJumpSpeed";
        public const string WallJumpLockSecondsItem = "wallJumpLockSeconds";
        public const string DoubleJumpHeightItem = "doubleJumpHeight";
        public const string AirJumpsItem = "airJumps";
        public const string DashSpeedItem = "dashSpeed";
        public const string DashSecondsItem = "dashSeconds";
        public const string DashCooldownSecondsItem = "dashCooldownSeconds";

        private const string _kind = "platformer tuning JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            StepsPerSecondItem,
            MaxStepsPerFrameItem,
            BodyWidthItem,
            BodyHeightItem,
            RunSpeedItem,
            GroundAccelerationItem,
            GroundDecelerationItem,
            AirControlItem,
            JumpHeightItem,
            JumpApexSecondsItem,
            JumpCutFactorItem,
            MaxFallSpeedItem,
            CoyoteSecondsItem,
            JumpBufferSecondsItem,
            WallSlideSpeedItem,
            WallJumpHeightItem,
            WallJumpSpeedItem,
            WallJumpLockSecondsItem,
            DoubleJumpHeightItem,
            AirJumpsItem,
            DashSpeedItem,
            DashSecondsItem,
            DashCooldownSecondsItem,
        };

        public static Spec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
                SpecJsonReader.Build(fields, ItemNames, () => new Spec(
                    fields.ReadInt(StepsPerSecondItem, Spec.DefaultStepsPerSecond),
                    fields.ReadInt(MaxStepsPerFrameItem, Spec.DefaultMaxStepsPerFrame),
                    fields.ReadFloat(BodyWidthItem, Spec.DefaultBodyWidth),
                    fields.ReadFloat(BodyHeightItem, Spec.DefaultBodyHeight),
                    fields.ReadFloat(RunSpeedItem, Spec.DefaultRunSpeed),
                    fields.ReadFloat(GroundAccelerationItem, Spec.DefaultGroundAcceleration),
                    fields.ReadFloat(GroundDecelerationItem, Spec.DefaultGroundDeceleration),
                    fields.ReadFloat(AirControlItem, Spec.DefaultAirControl),
                    fields.ReadFloat(JumpHeightItem, Spec.DefaultJumpHeight),
                    fields.ReadFloat(JumpApexSecondsItem, Spec.DefaultJumpApexSeconds),
                    fields.ReadFloat(JumpCutFactorItem, Spec.DefaultJumpCutFactor),
                    fields.ReadFloat(MaxFallSpeedItem, Spec.DefaultMaxFallSpeed),
                    fields.ReadFloat(CoyoteSecondsItem, Spec.DefaultCoyoteSeconds),
                    fields.ReadFloat(JumpBufferSecondsItem, Spec.DefaultJumpBufferSeconds),
                    fields.ReadFloat(WallSlideSpeedItem, Spec.DefaultWallSlideSpeed),
                    fields.ReadFloat(WallJumpHeightItem, Spec.DefaultWallJumpHeight),
                    fields.ReadFloat(WallJumpSpeedItem, Spec.DefaultWallJumpSpeed),
                    fields.ReadFloat(WallJumpLockSecondsItem, Spec.DefaultWallJumpLockSeconds),
                    fields.ReadFloat(DoubleJumpHeightItem, Spec.DefaultDoubleJumpHeight),
                    fields.ReadInt(AirJumpsItem, Spec.DefaultAirJumps),
                    fields.ReadFloat(DashSpeedItem, Spec.DefaultDashSpeed),
                    fields.ReadFloat(DashSecondsItem, Spec.DefaultDashSeconds),
                    fields.ReadFloat(DashCooldownSecondsItem, Spec.DefaultDashCooldownSeconds))));
        }

        // 調整値の誤りで遊べなくならないよう、読めなければ既定値で続け、理由を problems に 1 行残す (呼ぶ側がログに出す)。text が null なら見つからなかった。
        public static Spec Read(string text, string sourceName, ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            if (text == null)
            {
                problems.Add(Log.SourceMissing(sourceName ?? string.Empty));
                return Spec.Default;
            }

            try
            {
                return Parse(text, sourceName);
            }
            catch (TuningJsonException e)
            {
                problems.Add(Log.SourceRejected(e.Message));
                return Spec.Default;
            }
        }
    }
}

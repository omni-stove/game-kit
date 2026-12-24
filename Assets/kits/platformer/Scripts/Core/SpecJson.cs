using System.Collections.Generic;
using GameKit.Core;
using GameKit.World;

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
        public const string JumpHeightItem = JumpArcJson.JumpHeightItem;
        public const string JumpApexSecondsItem = JumpArcJson.JumpApexSecondsItem;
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
        public const string PlayerMaxHealthItem = "playerMaxHealth";
        public const string InvulnerableSecondsItem = "invulnerableSeconds";
        public const string KnockbackSpeedItem = "knockbackSpeed";
        public const string KnockbackHeightItem = "knockbackHeight";
        public const string KnockbackSecondsItem = "knockbackSeconds";
        public const string AttackReachItem = "attackReach";
        public const string AttackHeightItem = "attackHeight";
        public const string AttackDamageItem = "attackDamage";
        public const string AttackSecondsItem = "attackSeconds";
        public const string AttackCooldownSecondsItem = "attackCooldownSeconds";
        public const string SpikeDamageItem = "spikeDamage";
        public const string CameraHeightItem = "cameraHeight";
        public const string CameraDistanceItem = "cameraDistance";
        public const string BlinkSecondsItem = "blinkSeconds";
        public const string FlipbookStatesItem = "flipbookStates";
        public const string GhostItem = "ghost";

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
            PlayerMaxHealthItem,
            InvulnerableSecondsItem,
            KnockbackSpeedItem,
            KnockbackHeightItem,
            KnockbackSecondsItem,
            AttackReachItem,
            AttackHeightItem,
            AttackDamageItem,
            AttackSecondsItem,
            AttackCooldownSecondsItem,
            SpikeDamageItem,
            CameraHeightItem,
            CameraDistanceItem,
            BlinkSecondsItem,
            FlipbookStatesItem,
            GhostItem,
        };

        public static Spec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var flipbookFields = fields.Object(FlipbookStatesItem, FlipbookStateMapJson.ItemNames);
                var flipbookStates = flipbookFields == null ? null : FlipbookStateMapJson.Read(flipbookFields);
                return SpecJsonReader.Build(fields, ItemNames, () => new Spec(
                    fields.ReadInt(StepsPerSecondItem, Spec.DefaultStepsPerSecond),
                    fields.ReadInt(MaxStepsPerFrameItem, Spec.DefaultMaxStepsPerFrame),
                    fields.ReadFloat(BodyWidthItem, Spec.DefaultBodyWidth),
                    fields.ReadFloat(BodyHeightItem, Spec.DefaultBodyHeight),
                    fields.ReadFloat(RunSpeedItem, Spec.DefaultRunSpeed),
                    fields.ReadFloat(GroundAccelerationItem, Spec.DefaultGroundAcceleration),
                    fields.ReadFloat(GroundDecelerationItem, Spec.DefaultGroundDeceleration),
                    fields.ReadFloat(AirControlItem, Spec.DefaultAirControl),
                    JumpArcJson.Read(fields, Spec.DefaultJump),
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
                    fields.ReadFloat(DashCooldownSecondsItem, Spec.DefaultDashCooldownSeconds),
                    fields.ReadInt(PlayerMaxHealthItem, Spec.DefaultPlayerMaxHealth),
                    fields.ReadFloat(InvulnerableSecondsItem, Spec.DefaultInvulnerableSeconds),
                    fields.ReadFloat(KnockbackSpeedItem, Spec.DefaultKnockbackSpeed),
                    fields.ReadFloat(KnockbackHeightItem, Spec.DefaultKnockbackHeight),
                    fields.ReadFloat(KnockbackSecondsItem, Spec.DefaultKnockbackSeconds),
                    fields.ReadFloat(AttackReachItem, Spec.DefaultAttackReach),
                    fields.ReadFloat(AttackHeightItem, Spec.DefaultAttackHeight),
                    fields.ReadInt(AttackDamageItem, Spec.DefaultAttackDamage),
                    fields.ReadFloat(AttackSecondsItem, Spec.DefaultAttackSeconds),
                    fields.ReadFloat(AttackCooldownSecondsItem, Spec.DefaultAttackCooldownSeconds),
                    fields.ReadInt(SpikeDamageItem, Spec.DefaultSpikeDamage),
                    fields.ReadFloat(CameraHeightItem, Spec.DefaultCameraHeight),
                    fields.ReadFloat(CameraDistanceItem, Spec.DefaultCameraDistance),
                    fields.ReadFloat(BlinkSecondsItem, Spec.DefaultBlinkSeconds),
                    flipbookStates,
                    fields.ReadBool(GhostItem, Spec.DefaultGhost)));
            });
        }

        // 調整値の誤りで遊べなくならないよう、読めなければ既定値で続け、理由を problems に 1 行残す (呼ぶ側がログに出す)。text が null なら見つからなかった。
        public static Spec Read(string text, string sourceName, ICollection<string> problems)
        {
            return ContentSourceReader.ReadOr(new ContentSource(text, sourceName), Parse, Spec.Default, Log.Tag, problems);
        }
    }
}

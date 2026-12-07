using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.World;

namespace Action3D.Core
{
    public static class SpecJson
    {
        public const string StepsPerSecondItem = "stepsPerSecond";
        public const string MaxStepsPerFrameItem = "maxStepsPerFrame";
        public const string BodyRadiusItem = "bodyRadius";
        public const string BodyHeightItem = "bodyHeight";
        public const string RunSpeedItem = "runSpeed";
        public const string AccelerationItem = "acceleration";
        public const string DecelerationItem = "deceleration";
        public const string TurnDegreesPerSecondItem = "turnDegreesPerSecond";
        public const string AirControlItem = "airControl";
        public const string JumpHeightItem = JumpArcJson.JumpHeightItem;
        public const string JumpApexSecondsItem = JumpArcJson.JumpApexSecondsItem;
        public const string JumpCutFactorItem = "jumpCutFactor";
        public const string MaxFallSpeedItem = "maxFallSpeed";
        public const string CoyoteSecondsItem = "coyoteSeconds";
        public const string JumpBufferSecondsItem = "jumpBufferSeconds";
        public const string DoubleJumpHeightItem = "doubleJumpHeight";
        public const string AirJumpsItem = "airJumps";
        public const string WallJumpHeightItem = "wallJumpHeight";
        public const string WallJumpSpeedItem = "wallJumpSpeed";
        public const string WallJumpLockSecondsItem = "wallJumpLockSeconds";
        public const string GroundPoundHangSecondsItem = "groundPoundHangSeconds";
        public const string GroundPoundSpeedItem = "groundPoundSpeed";
        public const string MaxHealthItem = "maxHealth";
        public const string LivesItem = "lives";
        public const string CoinsPerHealItem = "coinsPerHeal";
        public const string PickupRadiusItem = "pickupRadius";
        public const string InvulnerableSecondsItem = "invulnerableSeconds";
        public const string KnockbackSpeedItem = "knockbackSpeed";
        public const string KnockbackHeightItem = "knockbackHeight";
        public const string KnockbackSecondsItem = "knockbackSeconds";
        public const string StompBounceHeightItem = "stompBounceHeight";
        public const string FallDamageItem = "fallDamage";
        public const string BlinkSecondsItem = "blinkSeconds";
        public const string PickupSpinDegreesPerSecondItem = "pickupSpinDegreesPerSecond";

        private const string _kind = "action3d tuning JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            StepsPerSecondItem,
            MaxStepsPerFrameItem,
            BodyRadiusItem,
            BodyHeightItem,
            RunSpeedItem,
            AccelerationItem,
            DecelerationItem,
            TurnDegreesPerSecondItem,
            AirControlItem,
            JumpHeightItem,
            JumpApexSecondsItem,
            JumpCutFactorItem,
            MaxFallSpeedItem,
            CoyoteSecondsItem,
            JumpBufferSecondsItem,
            DoubleJumpHeightItem,
            AirJumpsItem,
            WallJumpHeightItem,
            WallJumpSpeedItem,
            WallJumpLockSecondsItem,
            GroundPoundHangSecondsItem,
            GroundPoundSpeedItem,
            MaxHealthItem,
            LivesItem,
            CoinsPerHealItem,
            PickupRadiusItem,
            InvulnerableSecondsItem,
            KnockbackSpeedItem,
            KnockbackHeightItem,
            KnockbackSecondsItem,
            StompBounceHeightItem,
            FallDamageItem,
            BlinkSecondsItem,
            PickupSpinDegreesPerSecondItem,
        };

        public static Spec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
                SpecJsonReader.Build(fields, ItemNames, () => new Spec(
                    fields.ReadInt(StepsPerSecondItem, Spec.DefaultStepsPerSecond),
                    fields.ReadInt(MaxStepsPerFrameItem, Spec.DefaultMaxStepsPerFrame),
                    fields.ReadFloat(BodyRadiusItem, Spec.DefaultBodyRadius),
                    fields.ReadFloat(BodyHeightItem, Spec.DefaultBodyHeight),
                    fields.ReadFloat(RunSpeedItem, Spec.DefaultRunSpeed),
                    fields.ReadFloat(AccelerationItem, Spec.DefaultAcceleration),
                    fields.ReadFloat(DecelerationItem, Spec.DefaultDeceleration),
                    fields.ReadFloat(TurnDegreesPerSecondItem, Spec.DefaultTurnDegreesPerSecond),
                    fields.ReadFloat(AirControlItem, Spec.DefaultAirControl),
                    JumpArcJson.Read(fields, Spec.DefaultJump),
                    fields.ReadFloat(JumpCutFactorItem, Spec.DefaultJumpCutFactor),
                    fields.ReadFloat(MaxFallSpeedItem, Spec.DefaultMaxFallSpeed),
                    fields.ReadFloat(CoyoteSecondsItem, Spec.DefaultCoyoteSeconds),
                    fields.ReadFloat(JumpBufferSecondsItem, Spec.DefaultJumpBufferSeconds),
                    fields.ReadFloat(DoubleJumpHeightItem, Spec.DefaultDoubleJumpHeight),
                    fields.ReadInt(AirJumpsItem, Spec.DefaultAirJumps),
                    fields.ReadFloat(WallJumpHeightItem, Spec.DefaultWallJumpHeight),
                    fields.ReadFloat(WallJumpSpeedItem, Spec.DefaultWallJumpSpeed),
                    fields.ReadFloat(WallJumpLockSecondsItem, Spec.DefaultWallJumpLockSeconds),
                    fields.ReadFloat(GroundPoundHangSecondsItem, Spec.DefaultGroundPoundHangSeconds),
                    fields.ReadFloat(GroundPoundSpeedItem, Spec.DefaultGroundPoundSpeed),
                    fields.ReadInt(MaxHealthItem, Spec.DefaultMaxHealth),
                    fields.ReadInt(LivesItem, Spec.DefaultLives),
                    fields.ReadInt(CoinsPerHealItem, Spec.DefaultCoinsPerHeal),
                    fields.ReadFloat(PickupRadiusItem, Spec.DefaultPickupRadius),
                    fields.ReadFloat(InvulnerableSecondsItem, Spec.DefaultInvulnerableSeconds),
                    fields.ReadFloat(KnockbackSpeedItem, Spec.DefaultKnockbackSpeed),
                    fields.ReadFloat(KnockbackHeightItem, Spec.DefaultKnockbackHeight),
                    fields.ReadFloat(KnockbackSecondsItem, Spec.DefaultKnockbackSeconds),
                    fields.ReadFloat(StompBounceHeightItem, Spec.DefaultStompBounceHeight),
                    fields.ReadInt(FallDamageItem, Spec.DefaultFallDamage),
                    fields.ReadFloat(BlinkSecondsItem, Spec.DefaultBlinkSeconds),
                    fields.ReadFloat(PickupSpinDegreesPerSecondItem, Spec.DefaultPickupSpinDegreesPerSecond))));
        }

        // 調整値の誤りで遊べなくならないよう、読めなければ既定値で続け、理由を problems に 1 行残す (呼ぶ側がログに出す)。text が null なら見つからなかった。
        public static Spec Read(string text, string sourceName, ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            return ContentSourceReader.ReadOr(new ContentSource(text, sourceName), Parse, Spec.Default, Log.Tag, problems);
        }
    }
}

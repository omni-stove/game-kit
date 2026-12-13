using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace TopDown.Core
{
    public static class SpecJson
    {
        public const string PlayerRadiusItem = "playerRadius";
        public const string PlayerHeightItem = "playerHeight";
        public const string MoveSpeedItem = "moveSpeed";
        public const string AttackMoveFactorItem = "attackMoveFactor";
        public const string GravityItem = "gravity";
        public const string PlayerMaxHealthItem = "playerMaxHealth";
        public const string SlopeLimitDegreesItem = "slopeLimitDegrees";
        public const string StepOffsetItem = "stepOffset";
        public const string SkinWidthItem = "skinWidth";
        // core に AbilitySpec を JSON から読む型が無いので、回避の項目をここで読む。
        public const string DodgeDistanceItem = "dodgeDistance";
        public const string DodgeSecondsItem = "dodgeSeconds";
        public const string DodgeChargesItem = "dodgeCharges";
        public const string DodgeRechargeSecondsItem = "dodgeRechargeSeconds";
        public const string DodgeCooldownSecondsItem = "dodgeCooldownSeconds";
        public const string DodgeInvulnerableItem = "dodgeInvulnerable";
        public const string AttackItem = "attack";
        public const string TimeLimitSecondsItem = "timeLimitSeconds";
        public const string CameraOffsetItem = "cameraOffset";
        public const string ScorePerRoomItem = "scorePerRoom";
        public const string StepsPerSecondItem = "stepsPerSecond";
        public const string MaxStepsPerFrameItem = "maxStepsPerFrame";
        public const string HurtPoseSecondsItem = "hurtPoseSeconds";
        public const string FlipbookStatesItem = "flipbookStates";

        private const string _kind = "top-down tuning JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            PlayerRadiusItem,
            PlayerHeightItem,
            MoveSpeedItem,
            AttackMoveFactorItem,
            GravityItem,
            PlayerMaxHealthItem,
            SlopeLimitDegreesItem,
            StepOffsetItem,
            SkinWidthItem,
            DodgeDistanceItem,
            DodgeSecondsItem,
            DodgeChargesItem,
            DodgeRechargeSecondsItem,
            DodgeCooldownSecondsItem,
            DodgeInvulnerableItem,
            AttackItem,
            TimeLimitSecondsItem,
            CameraOffsetItem,
            ScorePerRoomItem,
            HealthBarJson.Item,
            StepsPerSecondItem,
            MaxStepsPerFrameItem,
            HurtPoseSecondsItem,
            FlipbookStatesItem,
        };

        public static Spec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var attack = JsonParts.ReadAttack(fields, AttackItem, Spec.DefaultAttack);
                var healthBar = HealthBarJson.Read(fields, Spec.DefaultHealthBar);
                var flipbookStates = FlipbookStateMapJson.Read(fields, FlipbookStatesItem, Spec.DefaultFlipbookStates);
                return SpecJsonReader.Build(fields, ItemNames, () => new Spec(
                    fields.ReadFloat(PlayerRadiusItem, Spec.DefaultPlayerRadius),
                    fields.ReadFloat(PlayerHeightItem, Spec.DefaultPlayerHeight),
                    fields.ReadFloat(MoveSpeedItem, Spec.DefaultMoveSpeed),
                    fields.ReadFloat(AttackMoveFactorItem, Spec.DefaultAttackMoveFactor),
                    fields.ReadFloat(GravityItem, Spec.DefaultGravity),
                    fields.ReadInt(PlayerMaxHealthItem, Spec.DefaultPlayerMaxHealth),
                    fields.ReadFloat(SlopeLimitDegreesItem, CapsuleMoverSpec.DefaultSlopeLimitDegrees),
                    fields.ReadFloat(StepOffsetItem, CapsuleMoverSpec.DefaultStepOffset),
                    fields.ReadFloat(SkinWidthItem, CapsuleMoverSpec.DefaultSkinWidth),
                    fields.ReadFloat(DodgeDistanceItem, Spec.DefaultDodgeDistance),
                    fields.ReadFloat(DodgeSecondsItem, Spec.DefaultDodgeSeconds),
                    fields.ReadInt(DodgeChargesItem, Spec.DefaultDodgeCharges),
                    fields.ReadFloat(DodgeRechargeSecondsItem, Spec.DefaultDodgeRechargeSeconds),
                    fields.ReadFloat(DodgeCooldownSecondsItem, Spec.DefaultDodgeCooldownSeconds),
                    fields.ReadBool(DodgeInvulnerableItem, Spec.DefaultDodgeInvulnerable),
                    attack,
                    fields.ReadFloat(TimeLimitSecondsItem, Spec.DefaultTimeLimitSeconds),
                    OptionalVector(fields, CameraOffsetItem),
                    fields.ReadInt(ScorePerRoomItem, Spec.DefaultScorePerRoom),
                    healthBar,
                    fields.ReadInt(StepsPerSecondItem, Spec.DefaultStepsPerSecond),
                    fields.ReadInt(MaxStepsPerFrameItem, Spec.DefaultMaxStepsPerFrame),
                    fields.ReadFloat(HurtPoseSecondsItem, Spec.DefaultHurtPoseSeconds),
                    flipbookStates));
            });
        }

        private static Vector3? OptionalVector(ServerDataJson.Fields fields, string name)
        {
            return fields.Find(name) == null ? (Vector3?)null : fields.ReadVector3(name);
        }
    }
}

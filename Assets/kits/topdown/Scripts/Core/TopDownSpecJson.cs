using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace TopDown.Core
{
    public static class TopDownSpecJson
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
        };

        public static TopDownSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var attack = TopDownJsonParts.ReadAttack(fields, AttackItem, TopDownSpec.DefaultAttack);
                return SpecJsonReader.Build(fields, ItemNames, () => new TopDownSpec(
                    fields.ReadFloat(PlayerRadiusItem, TopDownSpec.DefaultPlayerRadius),
                    fields.ReadFloat(PlayerHeightItem, TopDownSpec.DefaultPlayerHeight),
                    fields.ReadFloat(MoveSpeedItem, TopDownSpec.DefaultMoveSpeed),
                    fields.ReadFloat(AttackMoveFactorItem, TopDownSpec.DefaultAttackMoveFactor),
                    fields.ReadFloat(GravityItem, TopDownSpec.DefaultGravity),
                    fields.ReadInt(PlayerMaxHealthItem, TopDownSpec.DefaultPlayerMaxHealth),
                    fields.ReadFloat(SlopeLimitDegreesItem, CapsuleMoverSpec.DefaultSlopeLimitDegrees),
                    fields.ReadFloat(StepOffsetItem, CapsuleMoverSpec.DefaultStepOffset),
                    fields.ReadFloat(SkinWidthItem, CapsuleMoverSpec.DefaultSkinWidth),
                    fields.ReadFloat(DodgeDistanceItem, TopDownSpec.DefaultDodgeDistance),
                    fields.ReadFloat(DodgeSecondsItem, TopDownSpec.DefaultDodgeSeconds),
                    fields.ReadInt(DodgeChargesItem, TopDownSpec.DefaultDodgeCharges),
                    fields.ReadFloat(DodgeRechargeSecondsItem, TopDownSpec.DefaultDodgeRechargeSeconds),
                    fields.ReadFloat(DodgeCooldownSecondsItem, TopDownSpec.DefaultDodgeCooldownSeconds),
                    fields.ReadBool(DodgeInvulnerableItem, TopDownSpec.DefaultDodgeInvulnerable),
                    attack,
                    fields.ReadFloat(TimeLimitSecondsItem, TopDownSpec.DefaultTimeLimitSeconds),
                    OptionalVector(fields, CameraOffsetItem),
                    fields.ReadInt(ScorePerRoomItem, TopDownSpec.DefaultScorePerRoom)));
            });
        }

        private static Vector3? OptionalVector(ServerDataJson.Fields fields, string name)
        {
            return fields.Find(name) == null ? (Vector3?)null : fields.ReadVector3(name);
        }
    }
}

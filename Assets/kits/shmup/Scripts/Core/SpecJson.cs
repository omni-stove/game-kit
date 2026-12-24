using System.Collections.Generic;
using GameKit.Core;

namespace Shmup.Core
{
    public static class SpecJson
    {
        public const string ResourcePath = "Shmup/tuning";

        public const string StepsPerSecondItem = "stepsPerSecond";
        public const string MaxStepsPerFrameItem = "maxStepsPerFrame";
        public const string FieldWidthItem = "fieldWidth";
        public const string FieldHeightItem = "fieldHeight";
        public const string FieldMarginItem = "fieldMargin";
        public const string EnemyBulletCapacityItem = "enemyBulletCapacity";
        public const string ShotCapacityItem = "shotCapacity";
        public const string PlayerStartItem = "playerStart";
        public const string PlayerEdgeItem = "playerEdge";
        public const string MoveSpeedItem = "moveSpeed";
        public const string FocusSpeedItem = "focusSpeed";
        public const string StickDeadZoneItem = "stickDeadZone";
        public const string HitRadiusItem = "hitRadius";
        public const string GrazeRadiusItem = "grazeRadius";
        public const string LivesItem = "lives";
        public const string BombsItem = "bombs";
        public const string BombSecondsItem = "bombSeconds";
        public const string HitInvincibleSecondsItem = "hitInvincibleSeconds";
        public const string BlinkSecondsItem = "blinkSeconds";
        public const string GrazeScoreItem = "grazeScore";
        public const string PhaseClearsBulletsItem = "phaseClearsBullets";
        public const string ShotItem = "shot";
        public const string FocusShotItem = "focusShot";
        public const string PlayerVisualIdItem = "playerVisualId";
        public const string HitboxVisualIdItem = "hitboxVisualId";
        public const string BombVisualIdItem = "bombVisualId";
        public const string PlayerFlipbookItem = "playerFlipbook";
        public const string EnemyFlipbookItem = "enemyFlipbook";
        public const string EnemyHitSecondsItem = "enemyHitSeconds";
        public const string EnemyDownSecondsItem = "enemyDownSeconds";
        public const string MaxReplaysItem = "maxReplays";

        private const string _kind = "shmup tuning JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            StepsPerSecondItem,
            MaxStepsPerFrameItem,
            FieldWidthItem,
            FieldHeightItem,
            FieldMarginItem,
            EnemyBulletCapacityItem,
            ShotCapacityItem,
            PlayerStartItem,
            PlayerEdgeItem,
            MoveSpeedItem,
            FocusSpeedItem,
            StickDeadZoneItem,
            HitRadiusItem,
            GrazeRadiusItem,
            LivesItem,
            BombsItem,
            BombSecondsItem,
            HitInvincibleSecondsItem,
            BlinkSecondsItem,
            GrazeScoreItem,
            PhaseClearsBulletsItem,
            ShotItem,
            FocusShotItem,
            PlayerVisualIdItem,
            HitboxVisualIdItem,
            BombVisualIdItem,
            PlayerFlipbookItem,
            EnemyFlipbookItem,
            EnemyHitSecondsItem,
            EnemyDownSecondsItem,
            MaxReplaysItem,
        };

        public static Spec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var shot = JsonParts.ReadShot(fields, ShotItem, ShotSpec.DefaultWide);
                var focusShot = JsonParts.ReadShot(fields, FocusShotItem, ShotSpec.DefaultFocused);
                var playerStart = fields.ReadVector2(PlayerStartItem);
                var playerFlipbook = JsonParts.ReadFlipbookStates(fields, PlayerFlipbookItem, FlipbookStates.DefaultMap);
                var enemyFlipbook = JsonParts.ReadFlipbookStates(fields, EnemyFlipbookItem, FlipbookStates.DefaultMap);
                return SpecJsonReader.Build(fields, ItemNames, () => new Spec(
                    fields.ReadInt(StepsPerSecondItem, Spec.DefaultStepsPerSecond),
                    fields.ReadInt(MaxStepsPerFrameItem, Spec.DefaultMaxStepsPerFrame),
                    fields.ReadFloat(FieldWidthItem, Spec.DefaultFieldWidth),
                    fields.ReadFloat(FieldHeightItem, Spec.DefaultFieldHeight),
                    fields.ReadFloat(FieldMarginItem, Spec.DefaultFieldMargin),
                    fields.ReadInt(EnemyBulletCapacityItem, Spec.DefaultEnemyBulletCapacity),
                    fields.ReadInt(ShotCapacityItem, Spec.DefaultShotCapacity),
                    playerStart,
                    fields.ReadFloat(PlayerEdgeItem, Spec.DefaultPlayerEdge),
                    fields.ReadFloat(MoveSpeedItem, Spec.DefaultMoveSpeed),
                    fields.ReadFloat(FocusSpeedItem, Spec.DefaultFocusSpeed),
                    fields.ReadFloat(StickDeadZoneItem, Spec.DefaultStickDeadZone),
                    fields.ReadFloat(HitRadiusItem, Spec.DefaultHitRadius),
                    fields.ReadFloat(GrazeRadiusItem, Spec.DefaultGrazeRadius),
                    fields.ReadInt(LivesItem, Spec.DefaultLives),
                    fields.ReadInt(BombsItem, Spec.DefaultBombs),
                    fields.ReadFloat(BombSecondsItem, Spec.DefaultBombSeconds),
                    fields.ReadFloat(HitInvincibleSecondsItem, Spec.DefaultHitInvincibleSeconds),
                    fields.ReadInt(GrazeScoreItem, Spec.DefaultGrazeScore),
                    fields.ReadBool(PhaseClearsBulletsItem, Spec.DefaultPhaseClearsBullets),
                    shot,
                    focusShot,
                    fields.ReadString(PlayerVisualIdItem, Spec.DefaultPlayerVisualId),
                    fields.ReadString(HitboxVisualIdItem, Spec.DefaultHitboxVisualId),
                    fields.ReadString(BombVisualIdItem, Spec.DefaultBombVisualId),
                    fields.ReadFloat(BlinkSecondsItem, Spec.DefaultBlinkSeconds),
                    playerFlipbook,
                    enemyFlipbook,
                    fields.ReadFloat(EnemyHitSecondsItem, Spec.DefaultEnemyHitSeconds),
                    fields.ReadFloat(EnemyDownSecondsItem, Spec.DefaultEnemyDownSeconds),
                    fields.ReadInt(MaxReplaysItem, Spec.DefaultMaxReplays)));
            });
        }
    }
}

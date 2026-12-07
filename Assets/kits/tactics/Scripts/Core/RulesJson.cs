using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace Tactics.Core
{
    public static class RulesJson
    {
        public const string MinDamageItem = "minDamage";
        public const string AttackRatioItem = "attackRatio";
        public const string DefenseRatioItem = "defenseRatio";
        public const string DamageRoundingItem = "damageRounding";
        public const string CounterAttackItem = "counterAttack";
        public const string CounterMultiplierItem = "counterMultiplier";
        public const string TurnLimitItem = "turnLimit";
        public const string AutoEndTurnItem = "autoEndTurn";
        public const string EnemyStepSecondsItem = "enemyStepSeconds";
        public const string UnitMoveSpeedItem = "unitMoveSpeed";
        public const string CursorRepeatDelaySecondsItem = "cursorRepeatDelaySeconds";
        public const string CursorRepeatIntervalSecondsItem = "cursorRepeatIntervalSeconds";
        public const string CellSizeItem = "cellSize";
        public const string CellThicknessItem = "cellThickness";
        public const string UnitRadiusItem = "unitRadius";
        public const string UnitHeightItem = "unitHeight";
        public const string CameraOffsetItem = "cameraOffset";
        public const string MoveHighlightLiftItem = "moveHighlightLift";
        public const string AttackHighlightLiftItem = "attackHighlightLift";
        public const string CursorLiftItem = "cursorLift";

        private const string _kind = "tactics rules JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            MinDamageItem,
            CounterAttackItem,
            CounterMultiplierItem,
            TurnLimitItem,
            AutoEndTurnItem,
            EnemyStepSecondsItem,
            UnitMoveSpeedItem,
            CursorRepeatDelaySecondsItem,
            CursorRepeatIntervalSecondsItem,
            CellSizeItem,
            CellThicknessItem,
            UnitRadiusItem,
            UnitHeightItem,
            CameraOffsetItem,
            HealthBarJson.Item,
            AttackRatioItem,
            DefenseRatioItem,
            DamageRoundingItem,
            MoveHighlightLiftItem,
            AttackHighlightLiftItem,
            CursorLiftItem,
        };

        public static RulesSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var cameraOffset = fields.Find(CameraOffsetItem) == null ? (Vector3?)null : fields.ReadVector3(CameraOffsetItem);
                var healthBar = HealthBarJson.Read(fields, RulesSpec.DefaultHealthBar);
                var damageRounding = fields.ReadEnum(DamageRoundingItem, RulesSpec.DefaultDamageRounding);
                return SpecJsonReader.Build(fields, ItemNames, () => new RulesSpec(
                    fields.ReadInt(MinDamageItem, RulesSpec.DefaultMinDamage),
                    fields.ReadBool(CounterAttackItem, RulesSpec.DefaultCounterAttack),
                    fields.ReadFloat(CounterMultiplierItem, RulesSpec.DefaultCounterMultiplier),
                    fields.ReadInt(TurnLimitItem, RulesSpec.DefaultTurnLimit),
                    fields.ReadBool(AutoEndTurnItem, RulesSpec.DefaultAutoEndTurn),
                    fields.ReadFloat(EnemyStepSecondsItem, RulesSpec.DefaultEnemyStepSeconds),
                    fields.ReadFloat(UnitMoveSpeedItem, RulesSpec.DefaultUnitMoveSpeed),
                    fields.ReadFloat(CursorRepeatDelaySecondsItem, RulesSpec.DefaultCursorRepeatDelaySeconds),
                    fields.ReadFloat(CursorRepeatIntervalSecondsItem, RulesSpec.DefaultCursorRepeatIntervalSeconds),
                    fields.ReadFloat(CellSizeItem, RulesSpec.DefaultCellSize),
                    fields.ReadFloat(CellThicknessItem, RulesSpec.DefaultCellThickness),
                    fields.ReadFloat(UnitRadiusItem, RulesSpec.DefaultUnitRadius),
                    fields.ReadFloat(UnitHeightItem, RulesSpec.DefaultUnitHeight),
                    cameraOffset,
                    healthBar,
                    fields.ReadFloat(AttackRatioItem, RulesSpec.DefaultAttackRatio),
                    fields.ReadFloat(DefenseRatioItem, RulesSpec.DefaultDefenseRatio),
                    damageRounding,
                    fields.ReadFloat(MoveHighlightLiftItem, RulesSpec.DefaultMoveHighlightLift),
                    fields.ReadFloat(AttackHighlightLiftItem, RulesSpec.DefaultAttackHighlightLift),
                    fields.ReadFloat(CursorLiftItem, RulesSpec.DefaultCursorLift)));
            });
        }
    }
}

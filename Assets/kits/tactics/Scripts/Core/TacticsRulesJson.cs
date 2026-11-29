using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace Tactics.Core
{
    public static class TacticsRulesJson
    {
        public const string MinDamageItem = "minDamage";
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
        };

        public static TacticsRulesSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var cameraOffset = fields.Find(CameraOffsetItem) == null ? (Vector3?)null : fields.ReadVector3(CameraOffsetItem);
                return SpecJsonReader.Build(fields, ItemNames, () => new TacticsRulesSpec(
                    fields.ReadInt(MinDamageItem, TacticsRulesSpec.DefaultMinDamage),
                    fields.ReadBool(CounterAttackItem, TacticsRulesSpec.DefaultCounterAttack),
                    fields.ReadFloat(CounterMultiplierItem, TacticsRulesSpec.DefaultCounterMultiplier),
                    fields.ReadInt(TurnLimitItem, TacticsRulesSpec.DefaultTurnLimit),
                    fields.ReadBool(AutoEndTurnItem, TacticsRulesSpec.DefaultAutoEndTurn),
                    fields.ReadFloat(EnemyStepSecondsItem, TacticsRulesSpec.DefaultEnemyStepSeconds),
                    fields.ReadFloat(UnitMoveSpeedItem, TacticsRulesSpec.DefaultUnitMoveSpeed),
                    fields.ReadFloat(CursorRepeatDelaySecondsItem, TacticsRulesSpec.DefaultCursorRepeatDelaySeconds),
                    fields.ReadFloat(CursorRepeatIntervalSecondsItem, TacticsRulesSpec.DefaultCursorRepeatIntervalSeconds),
                    fields.ReadFloat(CellSizeItem, TacticsRulesSpec.DefaultCellSize),
                    fields.ReadFloat(CellThicknessItem, TacticsRulesSpec.DefaultCellThickness),
                    fields.ReadFloat(UnitRadiusItem, TacticsRulesSpec.DefaultUnitRadius),
                    fields.ReadFloat(UnitHeightItem, TacticsRulesSpec.DefaultUnitHeight),
                    cameraOffset));
            });
        }
    }
}

using System;
using System.Numerics;
using GameKit.Core;

namespace Tactics.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class TacticsRulesSpec
    {
        public const int DefaultMinDamage = 1;
        public const bool DefaultCounterAttack = true;
        public const float DefaultCounterMultiplier = 1f;
        public const int DefaultTurnLimit = 0;
        public const bool DefaultAutoEndTurn = true;
        public const float DefaultEnemyStepSeconds = 0.4f;
        public const float DefaultUnitMoveSpeed = 6f;
        public const float DefaultCursorRepeatDelaySeconds = 0.35f;
        public const float DefaultCursorRepeatIntervalSeconds = 0.08f;
        public const float DefaultCellSize = 1f;
        public const float DefaultCellThickness = 0.2f;
        public const float DefaultUnitRadius = 0.3f;
        public const float DefaultUnitHeight = 0.9f;

        public static readonly Vector3 DefaultCameraOffset = new Vector3(0f, 11f, -8f);

        public static readonly TacticsRulesSpec Default = new TacticsRulesSpec();

        public TacticsRulesSpec(
            int minDamage = DefaultMinDamage,
            bool counterAttack = DefaultCounterAttack,
            float counterMultiplier = DefaultCounterMultiplier,
            int turnLimit = DefaultTurnLimit,
            bool autoEndTurn = DefaultAutoEndTurn,
            float enemyStepSeconds = DefaultEnemyStepSeconds,
            float unitMoveSpeed = DefaultUnitMoveSpeed,
            float cursorRepeatDelaySeconds = DefaultCursorRepeatDelaySeconds,
            float cursorRepeatIntervalSeconds = DefaultCursorRepeatIntervalSeconds,
            float cellSize = DefaultCellSize,
            float cellThickness = DefaultCellThickness,
            float unitRadius = DefaultUnitRadius,
            float unitHeight = DefaultUnitHeight,
            Vector3? cameraOffset = null)
        {
            MinDamage = SpecGuard.NonNegative(minDamage, nameof(minDamage));
            CounterAttack = counterAttack;
            CounterMultiplier = SpecGuard.NonNegativeFinite(counterMultiplier, nameof(counterMultiplier));

            // 0 は「上限無し」と読む。負の数に意味を持たせないのは、0 と同じに読むか即座に時間切れにするかが書き手に分からないため。
            TurnLimit = SpecGuard.NonNegative(turnLimit, nameof(turnLimit));
            AutoEndTurn = autoEndTurn;
            EnemyStepSeconds = SpecGuard.NonNegativeFinite(enemyStepSeconds, nameof(enemyStepSeconds));
            UnitMoveSpeed = SpecGuard.PositiveFinite(unitMoveSpeed, nameof(unitMoveSpeed));
            CursorRepeatDelaySeconds = SpecGuard.NonNegativeFinite(cursorRepeatDelaySeconds, nameof(cursorRepeatDelaySeconds));

            // 0 秒の間隔は 1 フレームに何マスも進めてしまうので断る。
            CursorRepeatIntervalSeconds = SpecGuard.PositiveFinite(cursorRepeatIntervalSeconds, nameof(cursorRepeatIntervalSeconds));
            CellSize = SpecGuard.PositiveFinite(cellSize, nameof(cellSize));
            CellThickness = SpecGuard.PositiveFinite(cellThickness, nameof(cellThickness));
            UnitRadius = SpecGuard.PositiveFinite(unitRadius, nameof(unitRadius));

            // マスより太いユニットはとなりのマスのユニットと重なって見え、どのマスにいるか読めなくなる。
            if (UnitRadius * 2f > CellSize)
            {
                throw new ArgumentOutOfRangeException(nameof(unitRadius), unitRadius, "unitRadius must be at most half of cellSize (" + CellSize + ")");
            }

            UnitHeight = SpecGuard.PositiveFinite(unitHeight, nameof(unitHeight));
            if (UnitHeight < UnitRadius * 2f)
            {
                throw new ArgumentOutOfRangeException(nameof(unitHeight), unitHeight, "unitHeight must be at least twice unitRadius");
            }

            CameraOffset = cameraOffset ?? DefaultCameraOffset;
            if (!IsFinite(CameraOffset))
            {
                throw new ArgumentOutOfRangeException(nameof(cameraOffset), CameraOffset, "cameraOffset must be finite");
            }

            if (!(CameraOffset.Y > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(cameraOffset), CameraOffset, "cameraOffset must be above the board (y > 0) to look down");
            }
        }

        public int MinDamage { get; }

        public bool CounterAttack { get; }

        public float CounterMultiplier { get; }

        public int TurnLimit { get; }

        public bool AutoEndTurn { get; }

        public float EnemyStepSeconds { get; }

        public float UnitMoveSpeed { get; }

        public float CursorRepeatDelaySeconds { get; }

        public float CursorRepeatIntervalSeconds { get; }

        public float CellSize { get; }

        public float CellThickness { get; }

        public float UnitRadius { get; }

        public float UnitHeight { get; }

        public Vector3 CameraOffset { get; }

        public bool HasTurnLimit => TurnLimit > 0;

        // core の WorldGeometry は GameKit.World にあり、Tactics.Core は GameKit.Core だけを参照するので、ここで確かめる。
        private static bool IsFinite(Vector3 value)
        {
            return !float.IsNaN(value.X) && !float.IsInfinity(value.X)
                && !float.IsNaN(value.Y) && !float.IsInfinity(value.Y)
                && !float.IsNaN(value.Z) && !float.IsInfinity(value.Z);
        }
    }
}

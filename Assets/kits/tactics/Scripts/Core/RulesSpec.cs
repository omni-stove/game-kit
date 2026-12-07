using System;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace Tactics.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class RulesSpec
    {
        public const int DefaultMinDamage = 1;
        public const float DefaultAttackRatio = 1f;
        public const float DefaultDefenseRatio = 1f;

        // 反撃の倍率も切り捨てるので、比率で端数が出たときも同じ向きにそろえる。
        public const DamageRounding DefaultDamageRounding = DamageRounding.Floor;
        public const bool DefaultCounterAttack = true;
        public const float DefaultCounterMultiplier = 1f;
        public const int DefaultTurnLimit = 0;
        public const bool DefaultAutoEndTurn = true;
        public const float DefaultEnemyStepSeconds = 0.4f;
        public const float DefaultUnitMoveSpeed = 6f;
        public const float DefaultCursorRepeatDelaySeconds = HeldRepeat.DefaultDelaySeconds;
        public const float DefaultCursorRepeatIntervalSeconds = HeldRepeat.DefaultIntervalSeconds;
        public const float DefaultCellSize = 1f;
        public const float DefaultCellThickness = 0.2f;
        public const float DefaultUnitRadius = 0.3f;
        public const float DefaultUnitHeight = 0.9f;

        // 移動と攻撃の板が同じマスに重なったとき、攻撃の板を上に見せる。カーソルはその上に出す。
        public const float DefaultMoveHighlightLift = 0.01f;
        public const float DefaultAttackHighlightLift = 0.03f;
        public const float DefaultCursorLift = 0.05f;

        public static readonly Vector3 DefaultCameraOffset = new Vector3(0f, 11f, -8f);

        // マス 1 つの幅に収まるよう、core の既定より短く低くする。
        public static readonly HealthBarSpec DefaultHealthBar = new HealthBarSpec(width: 0.8f, height: 0.08f, depth: 0.1f, gap: 0.2f);

        public static readonly RulesSpec Default = new RulesSpec();

        public RulesSpec(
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
            Vector3? cameraOffset = null,
            HealthBarSpec healthBar = null,
            float attackRatio = DefaultAttackRatio,
            float defenseRatio = DefaultDefenseRatio,
            DamageRounding damageRounding = DefaultDamageRounding,
            float moveHighlightLift = DefaultMoveHighlightLift,
            float attackHighlightLift = DefaultAttackHighlightLift,
            float cursorLift = DefaultCursorLift)
        {
            // core の引数名は rounding なので、断られた項目を JSON の damageRounding で示せるよう先にここで確かめる。
            SpecGuard.Defined(damageRounding, nameof(damageRounding));
            DamageFormula = new StatDamageFormula(attackRatio, defenseRatio, minDamage, damageRounding);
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
            if (!WorldGeometry.IsFinite(CameraOffset))
            {
                throw new ArgumentOutOfRangeException(nameof(cameraOffset), CameraOffset, "cameraOffset must be finite");
            }

            if (!(CameraOffset.Y > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(cameraOffset), CameraOffset, "cameraOffset must be above the board (y > 0) to look down");
            }

            HealthBar = healthBar ?? DefaultHealthBar;
            MoveHighlightLift = SpecGuard.NonNegativeFinite(moveHighlightLift, nameof(moveHighlightLift));
            AttackHighlightLift = SpecGuard.NonNegativeFinite(attackHighlightLift, nameof(attackHighlightLift));
            CursorLift = SpecGuard.NonNegativeFinite(cursorLift, nameof(cursorLift));
        }

        // 攻撃から、守る側の防御と地形の補正を足したものを引く式。
        public StatDamageFormula DamageFormula { get; }

        public int MinDamage => DamageFormula.MinDamage;

        public float AttackRatio => DamageFormula.AttackRatio;

        public float DefenseRatio => DamageFormula.DefenseRatio;

        public DamageRounding DamageRounding => DamageFormula.Rounding;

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

        // ユニットの頭の上に浮かべる仮の体力バーの寸法と、頭との隙間。
        public HealthBarSpec HealthBar { get; }

        // マスの上の面から、移動の板・攻撃の板・カーソルを浮かせる高さ。
        public float MoveHighlightLift { get; }

        public float AttackHighlightLift { get; }

        public float CursorLift { get; }

        public bool HasTurnLimit => TurnLimit > 0;
    }
}

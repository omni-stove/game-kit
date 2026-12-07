using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 内容の JSON に書く戦闘の項目の読み方。skills・items の battle、enemies の actions・drops・elementRates、members の elementRates、rules の battle で使う。
    public static class BattleJson
    {
        public const string BattleItem = "battle";

        public const string TargetItem = "target";
        public const string KindItem = "kind";
        public const string PowerItem = "power";
        public const string FlatItem = "flat";
        public const string StatIdItem = "statId";
        public const string ElementIdItem = "elementId";
        public const string StatusIdItem = "statusId";
        public const string StatusChanceItem = "statusChance";
        public const string CanCriticalItem = "canCritical";

        public const string ActionsItem = "actions";
        public const string CommandItem = "command";
        public const string SkillIdItem = "skillId";
        public const string WeightItem = "weight";
        public const string MinHpFractionItem = "minHpFraction";
        public const string MaxHpFractionItem = "maxHpFraction";
        public const string FromTurnItem = "fromTurn";
        public const string UntilTurnItem = "untilTurn";

        public const string DropsItem = "drops";
        public const string RollsItem = "rolls";
        public const string EntriesItem = "entries";

        public const string ElementRatesItem = "elementRates";
        public const string RateItem = "rate";

        public const string EscapeChanceItem = "escapeChance";
        public const string FormulaItem = "formula";
        public const string TurnOrderItem = "turnOrder";
        public const string AttackItem = "attack";
        public const string StatusesItem = "statuses";

        public const string AttackStatIdItem = "attackStatId";
        public const string DefenseStatIdItem = "defenseStatId";
        public const string AttackRatioItem = "attackRatio";
        public const string DefenseRatioItem = "defenseRatio";
        public const string VarianceItem = "variance";
        public const string CriticalChanceItem = "criticalChance";
        public const string CriticalMultiplierItem = "criticalMultiplier";
        public const string GuardMultiplierItem = "guardMultiplier";
        public const string MinDamageItem = "minDamage";
        public const string RoundingItem = "rounding";

        public const string TurnsItem = "turns";
        public const string PhaseItem = "phase";
        public const string DamagePerTurnItem = "damagePerTurn";
        public const string SkipsTurnItem = "skipsTurn";
        public const string StaysAfterBattleItem = "staysAfterBattle";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> EffectItemNames { get; } = new[]
        {
            TargetItem, KindItem, PowerItem, FlatItem, StatIdItem, ElementIdItem, StatusIdItem, StatusChanceItem, CanCriticalItem,
        };

        public static IReadOnlyList<string> ActionItemNames { get; } = new[]
        {
            CommandItem, SkillIdItem, WeightItem, MinHpFractionItem, MaxHpFractionItem, FromTurnItem, UntilTurnItem,
        };

        public static IReadOnlyList<string> DropsItemNames { get; } = new[] { RollsItem, EntriesItem };

        public static IReadOnlyList<string> ElementRateItemNames { get; } = new[] { ElementIdItem, RateItem };

        public static IReadOnlyList<string> RulesItemNames { get; } = new[] { EscapeChanceItem, FormulaItem, TurnOrderItem, AttackItem, StatusesItem };

        public static IReadOnlyList<string> FormulaItemNames { get; } = new[]
        {
            AttackStatIdItem, DefenseStatIdItem, AttackRatioItem, DefenseRatioItem, VarianceItem,
            CriticalChanceItem, CriticalMultiplierItem, GuardMultiplierItem, MinDamageItem, RoundingItem,
        };

        public static IReadOnlyList<string> StatusItemNames { get; } = new[]
        {
            ContentJsonParts.IdItem, TurnsItem, PhaseItem, DamagePerTurnItem, SkipsTurnItem,
            ContentJsonParts.NameKeyItem, ContentJsonParts.VisualIdItem, StaysAfterBattleItem,
        };

        // 項目が無ければ null を返す (戦闘で使えない)。
        public static BattleEffectSpec ReadEffect(ServerDataJson.Fields parent, string name)
        {
            var fields = parent.Object(name, EffectItemNames);
            if (fields == null)
            {
                return null;
            }

            var target = fields.ReadEnum(TargetItem, BattleEffectSpec.DefaultTarget);
            var kind = fields.ReadEnum(KindItem, BattleEffectSpec.DefaultKind);
            var power = fields.ReadFloat(PowerItem, BattleEffectSpec.DefaultPower);
            var flat = fields.ReadInt(FlatItem, BattleEffectSpec.DefaultFlat);
            var statId = fields.ReadString(StatIdItem, null);
            var elementId = fields.ReadString(ElementIdItem, null);
            var statusId = fields.ReadString(StatusIdItem, null);
            var statusChance = fields.ReadFloat(StatusChanceItem, BattleEffectSpec.DefaultStatusChance);
            var canCritical = fields.ReadBool(CanCriticalItem, BattleEffectSpec.DefaultCanCritical);
            return SpecJsonReader.Build(
                fields, EffectItemNames, () => new BattleEffectSpec(target, kind, power, flat, statId, elementId, statusId, statusChance, canCritical));
        }

        public static List<EnemyActionSpec> ReadActions(ServerDataJson.Fields parent)
        {
            return SpecJsonReader.ReadList(parent, ActionsItem, ActionItemNames, entry =>
            {
                entry.Require(CommandItem);
                return new EnemyActionSpec(
                    entry.ReadEnum(CommandItem, BattleCommand.Attack),
                    entry.ReadString(SkillIdItem, null),
                    entry.ReadFloat(WeightItem, EnemyActionSpec.DefaultWeight),
                    entry.ReadFloat(MinHpFractionItem, EnemyActionSpec.DefaultMinHpFraction),
                    entry.ReadFloat(MaxHpFractionItem, EnemyActionSpec.DefaultMaxHpFraction),
                    entry.ReadInt(FromTurnItem, EnemyActionSpec.DefaultFromTurn),
                    entry.ReadInt(UntilTurnItem, EnemyActionSpec.DefaultUntilTurn));
            });
        }

        // 落とし物の表の Id は敵の Id にする。表は敵ごとに 1 つしか書けないため。
        public static LootTable ReadDrops(ServerDataJson.Fields parent, string enemyId)
        {
            var fields = parent.Object(DropsItem, DropsItemNames);
            if (fields == null)
            {
                return null;
            }

            var rolls = fields.ReadInt(RollsItem, LootTable.DefaultRolls);
            fields.Require(EntriesItem);
            var entries = SpecJsonReader.ReadList(fields, EntriesItem, LootJson.EntryItemNames, entry =>
            {
                var minCount = entry.ReadInt(LootJson.MinCountItem, LootEntry.DefaultMinCount);
                return new LootEntry(
                    SpecJsonReader.RequireText(entry, LootJson.ItemIdItem),
                    entry.ToFloat(entry.ItemPath(LootJson.WeightItem), entry.Require(LootJson.WeightItem)),
                    minCount,
                    entry.ReadInt(LootJson.MaxCountItem, minCount));
            });
            return SpecJsonReader.Build(fields, DropsItemNames, () => new LootTable(enemyId, entries, rolls));
        }

        public static List<ElementRate> ReadElementRates(ServerDataJson.Fields parent)
        {
            return SpecJsonReader.ReadList(parent, ElementRatesItem, ElementRateItemNames, entry => new ElementRate(
                SpecJsonReader.RequireText(entry, ElementIdItem),
                entry.ToFloat(entry.ItemPath(RateItem), entry.Require(RateItem))));
        }

        // 項目が無ければ null を返し、RulesSpec にキットの既定を使わせる。
        public static BattleRulesSpec ReadRules(ServerDataJson.Fields parent)
        {
            var fields = parent.Object(BattleItem, RulesItemNames);
            if (fields == null)
            {
                return null;
            }

            var escapeChance = fields.ReadFloat(EscapeChanceItem, BattleSpec.DefaultEscapeChance);
            var formula = ReadFormula(fields);
            var turnOrder = ReadTurnOrder(fields);
            var attack = ReadEffect(fields, AttackItem);
            var statuses = SpecJsonReader.ReadUniqueList(fields, StatusesItem, StatusItemNames, ReadStatus, s => s.Id, "status", MissingList.Empty);
            return SpecJsonReader.Build(fields, RulesItemNames, () => new BattleRulesSpec(formula, escapeChance, turnOrder, attack, statuses));
        }

        private static BattleFormulaSpec ReadFormula(ServerDataJson.Fields parent)
        {
            var fields = parent.Object(FormulaItem, FormulaItemNames);
            if (fields == null)
            {
                return null;
            }

            var attackStatId = fields.ReadString(AttackStatIdItem, BattleFormulaSpec.DefaultAttackStatId);
            var defenseStatId = fields.ReadString(DefenseStatIdItem, BattleFormulaSpec.DefaultDefenseStatId);
            var attackRatio = fields.ReadFloat(AttackRatioItem, BattleFormulaSpec.DefaultAttackRatio);
            var defenseRatio = fields.ReadFloat(DefenseRatioItem, BattleFormulaSpec.DefaultDefenseRatio);
            var variance = fields.ReadFloat(VarianceItem, BattleFormulaSpec.DefaultVariance);
            var criticalChance = fields.ReadFloat(CriticalChanceItem, BattleFormulaSpec.DefaultCriticalChance);
            var criticalMultiplier = fields.ReadFloat(CriticalMultiplierItem, BattleFormulaSpec.DefaultCriticalMultiplier);
            var guardMultiplier = fields.ReadFloat(GuardMultiplierItem, BattleFormulaSpec.DefaultGuardMultiplier);
            var minDamage = fields.ReadInt(MinDamageItem, BattleFormulaSpec.DefaultMinDamage);
            var rounding = fields.ReadEnum(RoundingItem, BattleFormulaSpec.DefaultRounding);
            return SpecJsonReader.Build(fields, FormulaItemNames, () => new BattleFormulaSpec(
                attackStatId, defenseStatId, attackRatio, defenseRatio, variance, criticalChance, criticalMultiplier, guardMultiplier, minDamage, rounding));
        }

        private static TurnOrderSpec ReadTurnOrder(ServerDataJson.Fields parent)
        {
            var fields = parent.Object(TurnOrderItem, TurnOrderJson.ItemNames);
            if (fields == null)
            {
                return null;
            }

            var speedStatId = fields.ReadString(TurnOrderJson.SpeedStatIdItem, TurnOrderSpec.DefaultSpeedStatId);
            var tieBreak = fields.ReadEnum(TurnOrderJson.TieBreakItem, TurnOrderSpec.DefaultTieBreak);
            var randomSpread = fields.ReadFloat(TurnOrderJson.RandomSpreadItem, TurnOrderSpec.DefaultRandomSpread);
            var joinersActThisRound = fields.ReadBool(TurnOrderJson.JoinersActThisRoundItem, TurnOrderSpec.DefaultJoinersActThisRound);
            return SpecJsonReader.Build(fields, TurnOrderJson.ItemNames, () => new TurnOrderSpec(speedStatId, tieBreak, randomSpread, joinersActThisRound));
        }

        private static BattleStatusSpec ReadStatus(ServerDataJson.Fields entry)
        {
            return new BattleStatusSpec(
                SpecJsonReader.RequireText(entry, ContentJsonParts.IdItem),
                entry.ReadInt(TurnsItem, BattleStatusSpec.DefaultTurns),
                entry.ReadEnum(PhaseItem, BattleStatusSpec.DefaultPhase),
                entry.ReadInt(DamagePerTurnItem, BattleStatusSpec.DefaultDamagePerTurn),
                entry.ReadBool(SkipsTurnItem, BattleStatusSpec.DefaultSkipsTurn),
                entry.ReadString(ContentJsonParts.NameKeyItem, null),
                entry.ReadString(ContentJsonParts.VisualIdItem, null),
                entry.ReadBool(StaysAfterBattleItem, BattleStatusSpec.DefaultStaysAfterBattle));
        }
    }
}

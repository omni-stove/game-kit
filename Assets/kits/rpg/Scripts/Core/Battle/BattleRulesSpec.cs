using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 戦闘のうちスキル・道具・敵・仲間ごとでない決まり。rules.json の battle に書き、書かない項目はキットの既定を使う。
    public sealed class BattleRulesSpec
    {
        public static BattleRulesSpec Default { get; } = new BattleRulesSpec();

        public BattleRulesSpec(
            BattleFormulaSpec formula = null,
            float escapeChance = BattleSpec.DefaultEscapeChance,
            TurnOrderSpec turnOrder = null,
            BattleEffectSpec attack = null,
            IReadOnlyList<BattleStatusSpec> statuses = null)
        {
            Formula = formula ?? BattleFormulaSpec.Default;
            EscapeChance = SpecGuard.Fraction(escapeChance, nameof(escapeChance));
            TurnOrder = turnOrder ?? TurnOrderSpec.Default;
            Attack = attack ?? BattleEffectSpec.DefaultAttack;
            Statuses = Array.AsReadOnly(SpecLists.UniqueById(statuses ?? Array.Empty<BattleStatusSpec>(), s => s.Id, nameof(statuses)));

            if (Attack.StatusId.Length > 0 && FindStatus(Attack.StatusId) == null)
            {
                throw new ArgumentException("the attack uses the status '" + Attack.StatusId + "', which is not in the statuses", nameof(attack));
            }
        }

        public BattleFormulaSpec Formula { get; }

        public float EscapeChance { get; }

        public TurnOrderSpec TurnOrder { get; }

        public BattleEffectSpec Attack { get; }

        public IReadOnlyList<BattleStatusSpec> Statuses { get; }

        public BattleStatusSpec FindStatus(string id) => SpecLists.FindById(Statuses, s => s.Id, id);
    }
}

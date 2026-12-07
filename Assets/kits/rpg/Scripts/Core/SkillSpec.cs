using GameKit.Core;

namespace Rpg.Core
{
    // battle が null のスキルは戦闘で使えない。
    public sealed class SkillSpec
    {
        public const int DefaultMpCost = 0;

        public SkillSpec(string id, string nameKey = null, string descriptionKey = null, string iconId = null, int mpCost = DefaultMpCost, BattleEffectSpec battle = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecGuard.NameKey(nameKey);
            DescriptionKey = SpecGuard.NameKey(descriptionKey);
            IconId = SpecGuard.ReferenceId(iconId);
            MpCost = SpecGuard.NonNegative(mpCost, nameof(mpCost));
            Battle = battle;
        }

        public string Id { get; }

        public string NameKey { get; }

        public string DescriptionKey { get; }

        public string IconId { get; }

        public int MpCost { get; }

        public BattleEffectSpec Battle { get; }
    }
}

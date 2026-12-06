using GameKit.Core;

namespace Rpg.Core
{
    public sealed class SkillSpec
    {
        public const int DefaultMpCost = 0;

        public SkillSpec(string id, string nameKey = null, string descriptionKey = null, string iconId = null, int mpCost = DefaultMpCost)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecGuard.NameKey(nameKey);
            DescriptionKey = SpecGuard.NameKey(descriptionKey);
            IconId = SpecGuard.ReferenceId(iconId);
            MpCost = SpecGuard.NonNegative(mpCost, nameof(mpCost));
        }

        public string Id { get; }

        public string NameKey { get; }

        public string DescriptionKey { get; }

        public string IconId { get; }

        public int MpCost { get; }
    }
}

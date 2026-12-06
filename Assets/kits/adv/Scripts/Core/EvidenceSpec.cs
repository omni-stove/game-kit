using GameKit.Core;

namespace Adv.Core
{
    public sealed class EvidenceSpec
    {
        public EvidenceSpec(string id, string nameKey, string descriptionKey = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecLists.Id(nameKey, nameof(nameKey));
            DescriptionKey = SpecGuard.NameKey(descriptionKey);
        }

        public string Id { get; }

        public string NameKey { get; }

        // 空なら説明を出さない。
        public string DescriptionKey { get; }
    }
}

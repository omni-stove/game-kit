using GameKit.Core;

namespace Brawler.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class ItemSpec
    {
        public ItemSpec(string id, int heal = 0, int score = 0, string nameKey = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            Heal = SpecGuard.NonNegative(heal, nameof(heal));
            Score = SpecGuard.NonNegative(score, nameof(score));
            NameKey = SpecGuard.NameKey(nameKey);
        }

        public string Id { get; }

        public int Heal { get; }

        public int Score { get; }

        public string NameKey { get; }
    }
}

namespace GameKit.Core
{
    public sealed class StoryFlagCondition
    {
        public const string DefaultComparison = StoryFlagRules.AtLeastKey;

        public const int DefaultValue = 1;

        // 比べ方は StoryFlagRules がキーで引くので、ここではキーを持つだけで、知っているキーかは使う側が確かめる。
        public StoryFlagCondition(string flag, string comparison = DefaultComparison, int value = DefaultValue)
        {
            Flag = SpecLists.Id(flag, nameof(flag));
            Comparison = SpecLists.Id(comparison, nameof(comparison));
            Value = value;
        }

        public string Flag { get; }

        public string Comparison { get; }

        public int Value { get; }

        public override string ToString()
        {
            return Flag + " " + Comparison + " " + Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}

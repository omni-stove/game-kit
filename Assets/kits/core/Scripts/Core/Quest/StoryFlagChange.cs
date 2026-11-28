namespace GameKit.Core
{
    public sealed class StoryFlagChange
    {
        public const string DefaultOperation = StoryFlagRules.SetKey;

        public const int DefaultValue = 1;

        // 変え方は StoryFlagRules がキーで引くので、ここではキーを持つだけで、知っているキーかは使う側が確かめる。
        public StoryFlagChange(string flag, string operation = DefaultOperation, int value = DefaultValue)
        {
            Flag = SpecLists.Id(flag, nameof(flag));
            Operation = SpecLists.Id(operation, nameof(operation));
            Value = value;
        }

        public string Flag { get; }

        public string Operation { get; }

        public int Value { get; }

        public override string ToString()
        {
            return Flag + " " + Operation + " " + Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}

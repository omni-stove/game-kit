namespace GameKit.Core
{
    public sealed class VoiceSlotSpec
    {
        // values を書かなければ枠の Id と同じ種類の候補から選ぶ。「from」と「to」のように同じ種類の候補を 2 つの枠で使うときだけ書く。
        public VoiceSlotSpec(string id, string values = null, bool required = true)
        {
            Id = SpecLists.Id(id, nameof(id));
            ValuesId = values == null ? Id : SpecLists.Id(values, nameof(values));
            Required = required;
        }

        public string Id { get; }

        public string ValuesId { get; }

        public bool Required { get; }
    }
}

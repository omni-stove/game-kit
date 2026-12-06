namespace Platformer.Core
{
    // 触れるとセーブする所。Id は部屋の中で 1 つにし、負けたときに戻る位置をセーブに部屋と Id で残す。
    public sealed class SavePointSpec
    {
        public SavePointSpec(string id, Spot at)
        {
            Id = ExitSpec.Required(id, nameof(id));
            At = at;
        }

        public string Id { get; }

        public Spot At { get; }
    }
}

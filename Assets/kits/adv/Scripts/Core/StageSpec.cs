using GameKit.Core;

namespace Adv.Core
{
    public sealed class StageSpec
    {
        public StageSpec(string id, string type, object data = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            Type = SpecLists.Id(type, nameof(type));
            Data = data;
        }

        public string Id { get; }

        // StageTypeSets で作った組に登録した段階の種類の Id
        public string Type { get; }

        // 中身の型は段階の種類ごとに違うので、object で持ち、検査と開始のときに種類が自分の型へ戻す。
        public object Data { get; }
    }
}

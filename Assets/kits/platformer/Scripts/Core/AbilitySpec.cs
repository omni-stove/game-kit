using GameKit.Core;

namespace Platformer.Core
{
    // 取得物で手に入る能力。名前と見た目は表示の文や型を持たず、キーの文字列 (nameKey・visualId) で引かせる。
    // 何ができるようになるかは Id で決まり (AbilitySet の Id は Player が使う)、他の Id はゲームが Has で見て使う。
    public sealed class AbilitySpec
    {
        public AbilitySpec(string id, string nameKey = null, string visualId = null)
        {
            Id = SpecGuard.RequiredReferenceId(id, nameof(id));
            NameKey = SpecGuard.NameKey(nameKey);
            VisualId = SpecGuard.ReferenceId(visualId);
        }

        public string Id { get; }

        public string NameKey { get; }

        public string VisualId { get; }
    }
}

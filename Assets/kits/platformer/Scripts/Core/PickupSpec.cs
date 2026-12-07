using GameKit.Core;

namespace Platformer.Core
{
    // 取ると能力が増える取得物。Id はマップ全体で 1 つにし、取ったかどうかをセーブに Id で残す。
    public sealed class PickupSpec
    {
        public PickupSpec(string id, string ability, Spot at)
        {
            Id = SpecGuard.RequiredReferenceId(id, nameof(id));
            Ability = SpecGuard.RequiredReferenceId(ability, nameof(ability));
            At = at;
        }

        public string Id { get; }

        // 増える能力の Id。abilities.json にある Id でなければならない。
        public string Ability { get; }

        public Spot At { get; }
    }
}

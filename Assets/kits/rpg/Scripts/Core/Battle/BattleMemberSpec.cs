using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    public sealed class BattleMemberSpec
    {
        public BattleMemberSpec(string memberId, IReadOnlyList<ElementRate> elementRates = null)
        {
            MemberId = SpecLists.Id(memberId, nameof(memberId));
            ElementRates = BattleSpecParts.Rates(elementRates, nameof(elementRates));
        }

        public string MemberId { get; }

        public IReadOnlyList<ElementRate> ElementRates { get; }
    }
}

using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 書いていない装備は誰でも付けられる。付けられる仲間を絞る装備だけを書けばよいようにするため。
    public sealed class GearWearersSpec
    {
        public GearWearersSpec(string itemId, IReadOnlyList<string> memberIds)
        {
            ItemId = SpecGuard.LowercaseUuid(itemId, nameof(itemId));
            MemberIds = ContentGuard.Ids(memberIds, false, nameof(memberIds));
            if (MemberIds.Count == 0)
            {
                throw new ArgumentException(nameof(memberIds) + " must name at least one member; a gear item nobody can wear cannot be used", nameof(memberIds));
            }
        }

        public string ItemId { get; }

        public IReadOnlyList<string> MemberIds { get; }

        public bool Allows(string memberId)
        {
            foreach (var id in MemberIds)
            {
                if (string.Equals(id, memberId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}

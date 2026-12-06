using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    public sealed class EndingStage
    {
        public EndingStage(string resultFlag, IReadOnlyList<EndingBranch> branches)
        {
            ResultFlag = SpecLists.Id(resultFlag, nameof(resultFlag));
            if (branches == null)
            {
                throw new ArgumentNullException(nameof(branches));
            }

            if (branches.Count == 0)
            {
                throw new ArgumentException("branches must have at least one branch", nameof(branches));
            }

            Branches = Array.AsReadOnly(SpecLists.UniqueById(branches, b => b.Id, nameof(branches)));

            // どの条件にも合わずに結末が無いまま止まらないよう、最後の分かれ道はいつも選べるものにさせる。
            var last = Branches[Branches.Count - 1];
            if (last.Conditions.Count > 0)
            {
                throw new ArgumentException("the last branch '" + last.Id + "' must have no conditions so that some ending always plays", nameof(branches));
            }
        }

        // 選んだ分かれ道の番号に 1 を足して書くフラグ。保存から戻したときに同じ結末を続けるためと、後の章の条件に使うために残す。
        public string ResultFlag { get; }

        // 書いた順に条件を見て、最初に満たしたものを選ぶ。
        public IReadOnlyList<EndingBranch> Branches { get; }

        public int IndexOf(string branchId)
        {
            for (var i = 0; i < Branches.Count; i++)
            {
                if (string.Equals(Branches[i].Id, branchId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}

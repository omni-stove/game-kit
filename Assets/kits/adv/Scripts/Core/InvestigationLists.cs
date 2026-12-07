using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    internal static class InvestigationLists
    {
        // 見つからなければ null
        public static string UnknownComparison(IReadOnlyList<StoryFlagCondition> conditions, StoryFlagRules rules)
        {
            foreach (var condition in conditions)
            {
                if (!rules.HasComparison(condition.Comparison))
                {
                    return condition.Comparison;
                }
            }

            return null;
        }
    }
}

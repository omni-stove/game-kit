using System;

namespace GameKit.Core
{
    public sealed class FactionRelationRule
    {
        public FactionRelationRule(string from, string to, FactionRelation relation)
        {
            From = SpecLists.Id(from, nameof(from));
            To = SpecLists.Id(to, nameof(to));

            // 自分の陣営とは常に味方なので、書けると表と答えが食い違う。
            if (string.Equals(From, To, StringComparison.Ordinal))
            {
                throw new ArgumentException(nameof(to) + " must differ from " + nameof(from) + " ('" + From + "')", nameof(to));
            }

            Relation = SpecGuard.Defined(relation, nameof(relation));
        }

        public string From { get; }

        public string To { get; }

        public FactionRelation Relation { get; }
    }
}

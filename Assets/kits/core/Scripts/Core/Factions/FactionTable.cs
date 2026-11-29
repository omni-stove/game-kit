using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class FactionTable
    {
        // 書き忘れた組を敵にすると味方を撃ててしまい、味方にすると敵を撃てなくなるので、どちらでもない中立にする。
        public const FactionRelation DefaultUnlistedRelation = FactionRelation.Neutral;

        public const bool DefaultSymmetric = true;

        // 陣営はゲームが決めるものなので、キットは空の表を既定にする。
        public static FactionTable Default { get; } = new FactionTable();

        private readonly Dictionary<(string, string), FactionRelation> _relations;
        private readonly HashSet<string> _ids;

        public FactionTable(
            IReadOnlyList<FactionSpec> factions = null,
            IReadOnlyList<FactionRelationRule> relations = null,
            FactionRelation unlistedRelation = DefaultUnlistedRelation,
            bool symmetric = DefaultSymmetric)
        {
            Factions = SpecLists.UniqueById(factions ?? Array.Empty<FactionSpec>(), f => f.Id, nameof(factions));
            UnlistedRelation = SpecGuard.Defined(unlistedRelation, nameof(unlistedRelation));
            Symmetric = symmetric;

            _ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var faction in Factions)
            {
                _ids.Add(faction.Id);
            }

            var rules = relations ?? Array.Empty<FactionRelationRule>();
            var copy = new FactionRelationRule[rules.Count];
            _relations = new Dictionary<(string, string), FactionRelation>();
            for (var i = 0; i < copy.Length; i++)
            {
                var rule = rules[i] ?? throw new ArgumentException(nameof(relations) + " must not contain null", nameof(relations));
                RequireListed(rule.From, nameof(relations));
                RequireListed(rule.To, nameof(relations));

                // 向きの無い表で両方の向きを書くと、どちらを使うかが並び順で決まってしまうので断る。
                if (!_relations.TryAdd(Key(rule.From, rule.To), rule.Relation))
                {
                    throw new ArgumentException(
                        nameof(relations) + " lists '" + rule.From + "' and '" + rule.To + "' twice" + (Symmetric ? " (in either order)" : string.Empty),
                        nameof(relations));
                }

                copy[i] = rule;
            }

            Relations = copy;
        }

        public IReadOnlyList<FactionSpec> Factions { get; }

        public IReadOnlyList<FactionRelationRule> Relations { get; }

        public FactionRelation UnlistedRelation { get; }

        // 片方だけが襲う関係 (獣は人を襲うが人は獣を敵としない、など) を書けるよう、向きを持たせるかを表で選ばせる。
        public bool Symmetric { get; }

        public bool Contains(string id)
        {
            return id != null && _ids.Contains(id);
        }

        public FactionSpec Find(string id)
        {
            return SpecLists.FindById(Factions, f => f.Id, id);
        }

        public bool TryGetRelation(string from, string to, out FactionRelation relation)
        {
            if (!Contains(from) || !Contains(to))
            {
                relation = UnlistedRelation;
                return false;
            }

            relation = Lookup(from, to);
            return true;
        }

        // 表に無い陣営は、データの誤りを既定の関係で隠さないよう断る。
        public FactionRelation Relation(string from, string to)
        {
            RequireListed(from, nameof(from));
            RequireListed(to, nameof(to));
            return Lookup(from, to);
        }

        public bool IsHostile(string from, string to) => Relation(from, to) == FactionRelation.Hostile;

        public bool IsFriendly(string from, string to) => Relation(from, to) == FactionRelation.Friendly;

        public bool IsNeutral(string from, string to) => Relation(from, to) == FactionRelation.Neutral;

        private FactionRelation Lookup(string from, string to)
        {
            if (string.Equals(from, to, StringComparison.Ordinal))
            {
                return FactionRelation.Friendly;
            }

            return _relations.TryGetValue(Key(from, to), out var relation) ? relation : UnlistedRelation;
        }

        private (string, string) Key(string from, string to)
        {
            if (Symmetric && string.CompareOrdinal(from, to) > 0)
            {
                return (to, from);
            }

            return (from, to);
        }

        private void RequireListed(string id, string paramName)
        {
            if (!Contains(id))
            {
                throw new ArgumentException("the faction '" + id + "' is not in the factions", paramName);
            }
        }
    }
}

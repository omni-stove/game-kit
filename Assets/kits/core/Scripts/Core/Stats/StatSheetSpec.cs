using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class StatSheetSpec
    {
        public static IReadOnlyList<StatModifierKind> DefaultOrder { get; } =
            Array.AsReadOnly(new[] { StatModifierKind.Flat, StatModifierKind.PercentAdd, StatModifierKind.Multiply });

        // どのステータスを持つかはゲームが決めるので、キットは空の一覧を既定にする。
        public static IReadOnlyList<StatSpec> DefaultStats { get; } = Array.AsReadOnly(Array.Empty<StatSpec>());

        public static StatSheetSpec Default { get; } = new StatSheetSpec();

        private readonly StatModifierKind[] _order;
        private readonly StatSpec[] _stats;

        public StatSheetSpec(IReadOnlyList<StatModifierKind> order = null, IReadOnlyList<StatSpec> stats = null)
        {
            _order = CopyOrder(order ?? DefaultOrder);
            _stats = SpecLists.UniqueById(stats ?? DefaultStats, s => s.Id, nameof(stats));
        }

        public IReadOnlyList<StatModifierKind> Order => _order;

        public IReadOnlyList<StatSpec> Stats => _stats;

        public StatSpec Find(string id)
        {
            return SpecLists.FindById(_stats, s => s.Id, id);
        }

        public StatSpec Require(string id)
        {
            var stat = Find(id);
            if (stat == null)
            {
                throw new ArgumentException("no stat has the id '" + id + "'", nameof(id));
            }

            return stat;
        }

        public float Compute(StatSpec stat, float baseValue, float flat, float percent, float multiplier)
        {
            if (stat == null)
            {
                throw new ArgumentNullException(nameof(stat));
            }

            var value = baseValue;
            foreach (var kind in _order)
            {
                switch (kind)
                {
                    case StatModifierKind.Flat:
                        value += flat;
                        break;
                    case StatModifierKind.PercentAdd:
                        value *= 1f + percent;
                        break;
                    case StatModifierKind.Multiply:
                        value *= multiplier;
                        break;
                }
            }

            return stat.Clamp(value);
        }

        private static StatModifierKind[] CopyOrder(IReadOnlyList<StatModifierKind> order)
        {
            var kinds = Enum.GetValues(typeof(StatModifierKind));
            if (order.Count != kinds.Length)
            {
                throw new ArgumentException(nameof(order) + " must list each of " + string.Join(", ", Enum.GetNames(typeof(StatModifierKind))) + " once", nameof(order));
            }

            var copy = new StatModifierKind[order.Count];
            var seen = new HashSet<StatModifierKind>();
            for (var i = 0; i < copy.Length; i++)
            {
                var kind = SpecGuard.Defined(order[i], nameof(order));
                if (!seen.Add(kind))
                {
                    throw new ArgumentException(nameof(order) + " lists " + kind + " twice", nameof(order));
                }

                copy[i] = kind;
            }

            return copy;
        }
    }
}

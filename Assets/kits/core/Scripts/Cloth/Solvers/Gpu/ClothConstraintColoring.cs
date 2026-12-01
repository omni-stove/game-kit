using System;
using System.Collections.Generic;

namespace GameKit.Cloth
{
    // Order[k] は色の順に並べ直した k 番目の拘束が、元の何番目だったか。同じ色の拘束は Order の上で連続する。
    public sealed class ClothConstraintColors
    {
        public static readonly ClothConstraintColors Empty = new ClothConstraintColors(Array.Empty<int>(), new[] { 0 });

        private readonly int[] _order;
        private readonly int[] _groupStarts;

        private ClothConstraintColors(int[] order, int[] groupStarts)
        {
            _order = order;
            _groupStarts = groupStarts;
        }

        public IReadOnlyList<int> Order => _order;

        public int ConstraintCount => _order.Length;

        public int GroupCount => _groupStarts.Length - 1;

        public int GroupStart(int group)
        {
            CheckGroup(group);
            return _groupStarts[group];
        }

        public int GroupLength(int group)
        {
            CheckGroup(group);
            return _groupStarts[group + 1] - _groupStarts[group];
        }

        internal static ClothConstraintColors Create(int[] order, int[] groupStarts)
        {
            return order.Length == 0 ? Empty : new ClothConstraintColors(order, groupStarts);
        }

        private void CheckGroup(int group)
        {
            if (group < 0 || group >= GroupCount)
            {
                throw new ArgumentOutOfRangeException(nameof(group), group, $"must be below the group count {GroupCount}");
            }
        }
    }

    // GPU は同じ色の拘束を 1 回の dispatch で並列に解くので、粒子を共有する拘束どうしを別の色に分ける。
    public static class ClothConstraintColoring
    {
        public static ClothConstraintColors Color(IReadOnlyList<ClothStretchConstraint> constraints, int particleCount)
        {
            if (constraints == null)
            {
                throw new ArgumentNullException(nameof(constraints));
            }

            const int perConstraint = 2;
            var particles = new int[constraints.Count * perConstraint];
            for (var i = 0; i < constraints.Count; i++)
            {
                particles[i * perConstraint] = constraints[i].ParticleA;
                particles[i * perConstraint + 1] = constraints[i].ParticleB;
            }

            return Color(particles, perConstraint, particleCount);
        }

        public static ClothConstraintColors Color(IReadOnlyList<ClothBendConstraint> constraints, int particleCount)
        {
            if (constraints == null)
            {
                throw new ArgumentNullException(nameof(constraints));
            }

            const int perConstraint = 4;
            var particles = new int[constraints.Count * perConstraint];
            for (var i = 0; i < constraints.Count; i++)
            {
                var c = constraints[i];
                particles[i * perConstraint] = c.ParticleA;
                particles[i * perConstraint + 1] = c.ParticleB;
                particles[i * perConstraint + 2] = c.ParticleC;
                particles[i * perConstraint + 3] = c.ParticleD;
            }

            return Color(particles, perConstraint, particleCount);
        }

        public static T[] Reorder<T>(IReadOnlyList<T> constraints, ClothConstraintColors colors)
        {
            if (constraints == null)
            {
                throw new ArgumentNullException(nameof(constraints));
            }

            if (colors == null)
            {
                throw new ArgumentNullException(nameof(colors));
            }

            if (constraints.Count != colors.ConstraintCount)
            {
                throw new ArgumentException(
                    $"the colors were made for {colors.ConstraintCount} constraints but got {constraints.Count}",
                    nameof(constraints));
            }

            var reordered = new T[constraints.Count];
            for (var i = 0; i < reordered.Length; i++)
            {
                reordered[i] = constraints[colors.Order[i]];
            }

            return reordered;
        }

        // 貪欲に、その拘束の粒子がまだ使っていない最も小さい色を割り当てる。
        // 色の中では元の順を保つので、色の順に並べ直した拘束をもう一度色分けしても同じ並びになる。
        private static ClothConstraintColors Color(int[] particles, int perConstraint, int particleCount)
        {
            if (particleCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(particleCount), particleCount, "must not be negative");
            }

            var constraintCount = particles.Length / perConstraint;
            if (constraintCount == 0)
            {
                return ClothConstraintColors.Empty;
            }

            var usedByParticle = new List<int>[particleCount];
            var seenBy = new List<int>();
            var colorOf = new int[constraintCount];
            for (var c = 0; c < constraintCount; c++)
            {
                var stamp = c + 1;
                for (var k = 0; k < perConstraint; k++)
                {
                    var particle = particles[c * perConstraint + k];
                    if (particle < 0 || particle >= particleCount)
                    {
                        throw new ArgumentException($"constraint {c} points at particle {particle} of {particleCount}", nameof(particles));
                    }

                    var used = usedByParticle[particle];
                    if (used == null)
                    {
                        continue;
                    }

                    foreach (var color in used)
                    {
                        seenBy[color] = stamp;
                    }
                }

                var free = 0;
                while (free < seenBy.Count && seenBy[free] == stamp)
                {
                    free++;
                }

                if (free == seenBy.Count)
                {
                    seenBy.Add(0);
                }

                colorOf[c] = free;
                for (var k = 0; k < perConstraint; k++)
                {
                    var particle = particles[c * perConstraint + k];
                    var used = usedByParticle[particle] ??= new List<int>();
                    if (!used.Contains(free))
                    {
                        used.Add(free);
                    }
                }
            }

            var groupStarts = new int[seenBy.Count + 1];
            foreach (var color in colorOf)
            {
                groupStarts[color + 1]++;
            }

            for (var g = 0; g < seenBy.Count; g++)
            {
                groupStarts[g + 1] += groupStarts[g];
            }

            var next = (int[])groupStarts.Clone();
            var order = new int[constraintCount];
            for (var c = 0; c < constraintCount; c++)
            {
                order[next[colorOf[c]]++] = c;
            }

            return ClothConstraintColors.Create(order, groupStarts);
        }
    }
}

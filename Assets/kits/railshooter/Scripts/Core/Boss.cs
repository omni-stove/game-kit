using System;
using System.Collections.Generic;
using System.Numerics;

namespace RailShooter.Core
{
    public sealed class Boss
    {
        private readonly List<BossPart> _parts = new List<BossPart>();

        internal Boss(BossKind kind, Vector3 center, RailPose end, Func<Vector3, float, int, Target> newTarget)
        {
            Kind = kind;
            Center = center;
            foreach (var part in kind.Parts)
            {
                var at = center + (end.Right * part.Offset.X) + (end.Up * part.Offset.Y) + (end.Forward * part.Offset.Z);
                _parts.Add(new BossPart(this, part, newTarget(at, part.Radius, part.Health)));
            }
        }

        public BossKind Kind { get; }

        public Vector3 Center { get; }

        public IReadOnlyList<BossPart> Parts => _parts;

        public int PartsLeft
        {
            get
            {
                var left = 0;
                foreach (var part in _parts)
                {
                    if (!part.IsDestroyed)
                    {
                        left++;
                    }
                }

                return left;
            }
        }

        public bool IsDestroyed => PartsLeft == 0;
    }
}

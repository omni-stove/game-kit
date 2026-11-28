using System.Numerics;
using GameKit.Core;

namespace GameKit.Samples.Minimal
{
    public sealed class MinimalTarget
    {
        public MinimalTarget(int index, int colliderId, Vector3 center, int maxHealth)
        {
            Index = index;
            ColliderId = colliderId;
            Center = center;
            Health = new Health(maxHealth);
        }

        public int Index { get; }

        // 組 (group) を当たりの Id と同じにするのは、壊れた的の当たりだけを SetGroupEnabled で切るため。
        public int ColliderId { get; }

        public Vector3 Center { get; }

        public Health Health { get; }

        public bool IsBroken => Health.IsDead;
    }
}

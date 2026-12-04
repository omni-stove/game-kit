using System.Numerics;
using GameKit.Core;

namespace GameKit.Samples.Minimal
{
    public sealed class MinimalTarget
    {
        public MinimalTarget(int index, int colliderId, Vector3 center, int maxHealth)
            : this(index, colliderId, center, maxHealth, MinimalSpec.DefaultTargetFactionId, true)
        {
        }

        public MinimalTarget(int index, int colliderId, Vector3 center, int maxHealth, string factionId, bool isHostile)
            : this(index, colliderId, center, maxHealth, factionId, isHostile, factionId)
        {
        }

        public MinimalTarget(int index, int colliderId, Vector3 center, int maxHealth, string factionId, bool isHostile, string codexId)
        {
            Index = index;
            ColliderId = colliderId;
            Center = center;
            Health = new Health(maxHealth);
            FactionId = SpecLists.Id(factionId, nameof(factionId));
            IsHostile = isHostile;
            CodexId = SpecLists.Id(codexId, nameof(codexId));
        }

        public int Index { get; }

        // 組 (group) を当たりの Id と同じにするのは、壊れた的の当たりだけを SetGroupEnabled で切るため。
        public int ColliderId { get; }

        public Vector3 Center { get; }

        public Health Health { get; }

        public string FactionId { get; }

        // 陣営の表はゲームの間に変わらないので、毎回の攻撃で引き直さず作るときに決めておく。
        public bool IsHostile { get; }

        public string CodexId { get; }

        public bool IsBroken => Health.IsDead;
    }
}

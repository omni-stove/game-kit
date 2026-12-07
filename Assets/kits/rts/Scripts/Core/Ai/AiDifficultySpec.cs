using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    public enum AiAttackTarget
    {
        // 覚えている敵の拠点のうち自分の拠点に近いもの。拠点を覚えていなければ、覚えている建物のうち近いもの。
        Base,

        // 覚えている敵の建物のうち自分の拠点に近いもの。
        Nearest,
    }

    // 難しさ 1 つ分の AI の振る舞い。
    public sealed class AiDifficultySpec
    {
        public const float DefaultReactionSeconds = 1f;
        public const float DefaultScoutSeconds = 30f;
        public const int DefaultAttackArmySize = 4;
        public const float DefaultAttackIntervalSeconds = 90f;
        public const AiAttackTarget DefaultAttackTarget = AiAttackTarget.Base;
        public const float DefaultRetreatHealth = 0.25f;
        public const float DefaultDefendRadius = 8f;
        public const float DefaultRallyDistance = 4f;
        public const float DefaultSameSpotDistance = 3f;
        public const string DefaultScoutUnitId = UnitSpec.SoldierId;

        // JSON の attackTarget に書く名前。AiAttackTarget の並びにそろえる。
        public static readonly IReadOnlyList<string> AttackTargetNames = Array.AsReadOnly(new[] { "base", "nearest" });

        public static readonly IReadOnlyList<string> DefaultBuildOrder = Array.AsReadOnly(new[] { BuildingSpec.BarracksId });

        public static readonly IReadOnlyList<AiMixSpec> DefaultUnitMix = Array.AsReadOnly(new[]
        {
            new AiMixSpec(UnitSpec.WorkerId, 1f),
            new AiMixSpec(UnitSpec.SoldierId, 2f),
        });

        public AiDifficultySpec(
            string id,
            string nameKey = null,
            float reactionSeconds = DefaultReactionSeconds,
            IReadOnlyList<string> buildOrder = null,
            IReadOnlyList<AiMixSpec> unitMix = null,
            string scoutUnitId = DefaultScoutUnitId,
            float scoutSeconds = DefaultScoutSeconds,
            int attackArmySize = DefaultAttackArmySize,
            float attackIntervalSeconds = DefaultAttackIntervalSeconds,
            AiAttackTarget attackTarget = DefaultAttackTarget,
            float retreatHealth = DefaultRetreatHealth,
            float defendRadius = DefaultDefendRadius,
            float rallyDistance = DefaultRallyDistance,
            float sameSpotDistance = DefaultSameSpotDistance)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecGuard.NameKey(nameKey);
            ReactionSeconds = SpecGuard.PositiveFinite(reactionSeconds, nameof(reactionSeconds));

            var order = new List<string>();
            foreach (var buildingId in buildOrder ?? DefaultBuildOrder)
            {
                order.Add(SpecLists.Id(buildingId, nameof(buildOrder)));
            }

            BuildOrder = order.AsReadOnly();
            UnitMix = Array.AsReadOnly(SpecLists.UniqueById(unitMix ?? DefaultUnitMix, mix => mix.UnitId, nameof(unitMix)));
            ScoutUnitId = SpecGuard.ReferenceId(scoutUnitId);
            ScoutSeconds = SpecGuard.NonNegativeFinite(scoutSeconds, nameof(scoutSeconds));
            AttackArmySize = SpecGuard.AtLeast(attackArmySize, 1, nameof(attackArmySize));
            AttackIntervalSeconds = SpecGuard.NonNegativeFinite(attackIntervalSeconds, nameof(attackIntervalSeconds));
            AttackTarget = SpecGuard.Defined(attackTarget, nameof(attackTarget));
            RetreatHealth = SpecGuard.Fraction(retreatHealth, nameof(retreatHealth));
            DefendRadius = SpecGuard.NonNegativeFinite(defendRadius, nameof(defendRadius));
            RallyDistance = SpecGuard.NonNegativeFinite(rallyDistance, nameof(rallyDistance));
            SameSpotDistance = SpecGuard.NonNegativeFinite(sameSpotDistance, nameof(sameSpotDistance));
        }

        public string Id { get; }

        // 難しさを選ぶ画面に出す名前の鍵。
        public string NameKey { get; }

        // 考え直す間隔の秒。敵が来てから応じるまで、最も長くてこれだけ遅れる。
        public float ReactionSeconds { get; }

        // 建てる建物の Id の順番。同じ Id を 2 度書くと 2 つ目を建てる。壊された分は、その段に戻って建て直す。
        public IReadOnlyList<string> BuildOrder { get; }

        public IReadOnlyList<AiMixSpec> UnitMix { get; }

        // 偵察に出すユニットの Id。空なら偵察しない。
        public string ScoutUnitId { get; }

        // 試合を始めてから偵察に出すまでの秒。
        public float ScoutSeconds { get; }

        // 拠点に集まった兵がこの数に達したら攻める。
        public int AttackArmySize { get; }

        // 試合を始めてから最初に攻めるまでと、攻めに出てから次に攻めるまでの秒。
        public float AttackIntervalSeconds { get; }

        public AiAttackTarget AttackTarget { get; }

        // 攻めに出た兵の体力が、最大のこの割合より減ったら拠点へ引く。0 なら引かない。
        public float RetreatHealth { get; }

        // 自分の建物からこのマスの数の内に敵が見えたら、守りに戻る。
        public float DefendRadius { get; }

        // 兵を集める場所の、拠点の縁からマップの中央へ向けたマスの数。
        public float RallyDistance { get; }

        // 兵がすでにこのマスの数の内へ向かっていれば、命令を出し直さない。集める場所にこれより近い兵は集め直さない。
        public float SameSpotDistance { get; }

        public static IdTable<AiDifficultySpec> Create(IReadOnlyList<AiDifficultySpec> difficulties)
        {
            return new IdTable<AiDifficultySpec>(difficulties, difficulty => difficulty.Id, AiJson.DifficultiesItem, false);
        }
    }
}

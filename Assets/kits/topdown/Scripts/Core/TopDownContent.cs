using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace TopDown.Core
{
    // 別々の JSON から読んだ調整値・敵の種類・動き・部屋の並びを 1 つにまとめ、ファイルをまたぐ参照 (部屋の敵の種類・種類の動き) を
    // 遊び始める前に確かめる。どれか 1 つの誤りで途中から敵が動かなくなるのを、読んだ時点で既定値に戻して避けるため。
    public sealed class TopDownContent
    {
        private readonly Dictionary<string, BehaviorTreeSpec> _behaviors = new Dictionary<string, BehaviorTreeSpec>(StringComparer.Ordinal);

        public TopDownContent(
            TopDownSpec spec,
            StaminaSpec stamina,
            TopDownEnemyCatalog enemies,
            IReadOnlyList<BehaviorTreeSpec> behaviors,
            TopDownLayoutSpec layout)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Stamina = stamina ?? throw new ArgumentNullException(nameof(stamina));
            Enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
            Layout = layout ?? throw new ArgumentNullException(nameof(layout));
            if (behaviors == null)
            {
                throw new ArgumentNullException(nameof(behaviors));
            }

            foreach (var use in TopDownUses.All)
            {
                if (!stamina.Knows(use))
                {
                    throw new ArgumentException("stamina has no cost for '" + use + "'", nameof(stamina));
                }
            }

            var trees = new List<BehaviorTreeSpec>();
            foreach (var tree in behaviors)
            {
                if (tree == null)
                {
                    throw new ArgumentException("behaviors must not contain null", nameof(behaviors));
                }

                if (!_behaviors.TryAdd(tree.Id, tree))
                {
                    throw new ArgumentException("behavior tree id '" + tree.Id + "' is used by more than one tree", nameof(behaviors));
                }

                TopDownBrain.Check(tree);
                trees.Add(tree);
            }

            Behaviors = new ReadOnlyCollection<BehaviorTreeSpec>(trees);
            foreach (var kind in enemies.Kinds)
            {
                if (!_behaviors.ContainsKey(kind.BehaviorId))
                {
                    throw new ArgumentException("enemy kind '" + kind.Id + "' uses behavior tree '" + kind.BehaviorId + "', which is not in the behaviors", nameof(behaviors));
                }
            }

            // 扉より太いプレイヤーは次の部屋へ進めず、勝てなくなる。
            if (!(layout.DoorWidth > spec.PlayerRadius * 2f))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(layout), layout.DoorWidth, "the doors (" + layout.DoorWidth + ") must be wider than the player (" + (spec.PlayerRadius * 2f) + ")");
            }

            foreach (var room in layout.Rooms)
            {
                foreach (var enemy in room.Enemies)
                {
                    if (!enemies.Contains(enemy.Kind))
                    {
                        throw new ArgumentException("room '" + room.Id + "' places enemy kind '" + enemy.Kind + "', which is not in the enemies", nameof(layout));
                    }
                }
            }
        }

        public static TopDownContent Default { get; } = new TopDownContent(
            TopDownSpec.Default, TopDownUses.DefaultStamina, TopDownEnemyCatalog.Default, TopDownBrain.DefaultTrees, TopDownLayoutSpec.Default);

        public TopDownSpec Spec { get; }

        public StaminaSpec Stamina { get; }

        public TopDownEnemyCatalog Enemies { get; }

        public IReadOnlyList<BehaviorTreeSpec> Behaviors { get; }

        public TopDownLayoutSpec Layout { get; }

        public BehaviorTreeSpec BehaviorOf(TopDownEnemySpec kind)
        {
            if (kind == null)
            {
                throw new ArgumentNullException(nameof(kind));
            }

            if (!_behaviors.TryGetValue(kind.BehaviorId, out var tree))
            {
                throw new ArgumentOutOfRangeException(nameof(kind), kind.BehaviorId, "no behavior tree with this id");
            }

            return tree;
        }
    }
}

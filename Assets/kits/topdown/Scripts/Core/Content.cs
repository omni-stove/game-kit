using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace TopDown.Core
{
    // 別々の JSON から読んだ調整値・敵の種類・動き・部屋の並びを 1 つにまとめ、ファイルをまたぐ参照 (部屋の敵の種類・種類の動き) を
    // 遊び始める前に確かめる。どれか 1 つの誤りで途中から敵が動かなくなるのを、読んだ時点で既定値に戻して避けるため。
    public sealed class Content
    {
        private readonly Dictionary<string, BehaviorTreeSpec> _behaviors = new Dictionary<string, BehaviorTreeSpec>(StringComparer.Ordinal);

        public Content(
            Spec spec,
            StaminaSpec stamina,
            EnemyCatalog enemies,
            IReadOnlyList<BehaviorTreeSpec> behaviors,
            LayoutSpec layout)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Stamina = stamina ?? throw new ArgumentNullException(nameof(stamina));
            Enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
            Layout = layout ?? throw new ArgumentNullException(nameof(layout));
            if (behaviors == null)
            {
                throw new ArgumentNullException(nameof(behaviors));
            }

            foreach (var use in Uses.All)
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

                Brain.Check(tree);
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

            // 体の半径は tuning.json と enemies.json にあり rooms.json だけでは測れないので、壁に埋まる出現位置はまとめたここで断る。
            if (!layout.HasRoomFor(0, layout.PlayerSpawn, spec.PlayerRadius))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(layout), layout.PlayerSpawn, "playerSpawn puts the player (radius " + spec.PlayerRadius + ") into a wall of room '" + layout.Rooms[0].Id + "'");
            }

            for (var i = 0; i < layout.Rooms.Count; i++)
            {
                var room = layout.Rooms[i];
                foreach (var enemy in room.Enemies)
                {
                    if (!enemies.Contains(enemy.Kind))
                    {
                        throw new ArgumentException("room '" + room.Id + "' places enemy kind '" + enemy.Kind + "', which is not in the enemies", nameof(layout));
                    }

                    var radius = enemies.Find(enemy.Kind).Radius;
                    if (!layout.HasRoomFor(i, enemy.Position, radius))
                    {
                        throw new ArgumentOutOfRangeException(
                            nameof(layout), enemy.Position, "room '" + room.Id + "' puts enemy kind '" + enemy.Kind + "' (radius " + radius + ") into a wall");
                    }
                }
            }
        }

        public static Content Default { get; } = new Content(
            Spec.Default, Uses.DefaultStamina, EnemyCatalog.Default, Brain.DefaultTrees, LayoutSpec.Default);

        public Spec Spec { get; }

        public StaminaSpec Stamina { get; }

        public EnemyCatalog Enemies { get; }

        public IReadOnlyList<BehaviorTreeSpec> Behaviors { get; }

        public LayoutSpec Layout { get; }

        public BehaviorTreeSpec BehaviorOf(EnemySpec kind)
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

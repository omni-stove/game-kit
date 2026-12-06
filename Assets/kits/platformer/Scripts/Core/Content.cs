using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace Platformer.Core
{
    // 別々の JSON から読んだ調整値・能力・敵の種類・動き・マップを 1 つにまとめ、ファイルをまたぐ参照 (取得物の能力・部屋の敵の種類・種類の動き・
    // 出口の幅と体の大きさ) を遊び始める前に確かめる。どれか 1 つの誤りで途中から進めなくなるのを、読んだ時点で既定値に戻して避けるため。
    public sealed class Content
    {
        private readonly Dictionary<string, BehaviorTreeSpec> _behaviors = new Dictionary<string, BehaviorTreeSpec>(StringComparer.Ordinal);

        public Content(Spec spec, AbilityCatalog abilities, EnemyCatalog enemies, IReadOnlyList<BehaviorTreeSpec> behaviors, MapSpec map)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Abilities = abilities ?? throw new ArgumentNullException(nameof(abilities));
            Enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
            Map = map ?? throw new ArgumentNullException(nameof(map));
            if (behaviors == null)
            {
                throw new ArgumentNullException(nameof(behaviors));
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

            foreach (var room in map.Rooms)
            {
                foreach (var pickup in room.Pickups)
                {
                    if (!abilities.Contains(pickup.Ability))
                    {
                        throw new ArgumentException(
                            "room '" + room.Id + "' pickup '" + pickup.Id + "' gives ability '" + pickup.Ability + "', which is not in the abilities", nameof(map));
                    }
                }

                foreach (var enemy in room.Enemies)
                {
                    if (!enemies.Contains(enemy.Kind))
                    {
                        throw new ArgumentException("room '" + room.Id + "' places enemy kind '" + enemy.Kind + "', which is not in the enemies", nameof(map));
                    }
                }

                // 体より狭い出口は通れず、その先の部屋へ行けなくなる。
                foreach (var exit in room.Exits)
                {
                    var opening = exit.Length * map.TileSize;
                    var needed = exit.IsVertical ? spec.BodyWidth : spec.BodyHeight;
                    if (opening < needed)
                    {
                        throw new ArgumentException(
                            "room '" + room.Id + "' exit '" + exit.Id + "' is " + opening + " wide, narrower than the player (" + needed + ")", nameof(map));
                    }
                }
            }
        }

        public static Content Default { get; } = new Content(Spec.Default, AbilityCatalog.Default, EnemyCatalog.Default, Brain.DefaultTrees, MapSpec.Default);

        public Spec Spec { get; }

        public AbilityCatalog Abilities { get; }

        public EnemyCatalog Enemies { get; }

        public IReadOnlyList<BehaviorTreeSpec> Behaviors { get; }

        public MapSpec Map { get; }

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

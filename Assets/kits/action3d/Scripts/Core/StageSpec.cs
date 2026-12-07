using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace Action3D.Core
{
    // 1 つのステージの定義。遊ぶときは CreateStage で当たりの Stage を作り、置いた物は Id で引く。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class StageSpec
    {
        public const float DefaultFallLimit = -20f;

        public StageSpec(
            string id,
            Vector3 start,
            float fallLimit = DefaultFallLimit,
            IReadOnlyList<Aabb3> blocks = null,
            IReadOnlyList<PlatformSpec> platforms = null,
            IReadOnlyList<Checkpoint> checkpoints = null,
            IReadOnlyList<PickupSpec> stars = null,
            IReadOnlyList<PickupSpec> coins = null,
            IReadOnlyList<PlacedEnemySpec> enemies = null,
            IReadOnlyList<DoorSpec> doors = null,
            string nameKey = null,
            string visualId = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecGuard.NameKey(nameKey);
            VisualId = SpecGuard.ReferenceId(visualId);
            Start = start;
            FallLimit = fallLimit;
            Blocks = Copy(blocks);
            Platforms = CopyUnique(platforms, p => p.Id, nameof(platforms));
            Checkpoints = CopyUnique(checkpoints, c => c.Id, nameof(checkpoints));
            Stars = CopyUnique(stars, s => s.Id, nameof(stars));
            Coins = CopyUnique(coins, c => c.Id, nameof(coins));
            Enemies = CopyUnique(enemies, e => e.Id, nameof(enemies));
            Doors = CopyUnique(doors, d => d.Id, nameof(doors));

            // 始めの位置・落ちる高さ・チェックポイントは Stage と同じ検査で断るため、一度作ってみる。
            CreateStage(null);
        }

        public string Id { get; }

        public string NameKey { get; }

        public string VisualId { get; }

        // 入ったときと、まだどのチェックポイントにも触れずに落ちたときの足元の位置。ハブなら星を取って戻ったときもここ。
        public Vector3 Start { get; }

        public float FallLimit { get; }

        public IReadOnlyList<Aabb3> Blocks { get; }

        public IReadOnlyList<PlatformSpec> Platforms { get; }

        public IReadOnlyList<Checkpoint> Checkpoints { get; }

        public IReadOnlyList<PickupSpec> Stars { get; }

        public IReadOnlyList<PickupSpec> Coins { get; }

        public IReadOnlyList<PlacedEnemySpec> Enemies { get; }

        public IReadOnlyList<DoorSpec> Doors { get; }

        // 当たりの Stage を新しく作る。closed には閉じている扉の箱を渡し、壁として足す。
        public Stage CreateStage(IEnumerable<Aabb3> closed)
        {
            var blocks = new List<Aabb3>(Blocks);
            if (closed != null)
            {
                blocks.AddRange(closed);
            }

            var platforms = new MovingPlatform[Platforms.Count];
            for (var i = 0; i < platforms.Length; i++)
            {
                platforms[i] = Platforms[i].Create();
            }

            return new Stage(blocks, platforms, Checkpoints, Start, FallLimit);
        }

        public PickupSpec FindStar(string id)
        {
            return Find(Stars, id, s => s.Id);
        }

        public PickupSpec FindCoin(string id)
        {
            return Find(Coins, id, c => c.Id);
        }

        public PlacedEnemySpec FindEnemy(string id)
        {
            return Find(Enemies, id, e => e.Id);
        }

        public DoorSpec FindDoor(string id)
        {
            return Find(Doors, id, d => d.Id);
        }

        private static T Find<T>(IReadOnlyList<T> items, string id, Func<T, string> idOf)
            where T : class
        {
            foreach (var item in items)
            {
                if (string.Equals(idOf(item), id, StringComparison.Ordinal))
                {
                    return item;
                }
            }

            return null;
        }

        private static ReadOnlyCollection<Aabb3> Copy(IReadOnlyList<Aabb3> items)
        {
            return new ReadOnlyCollection<Aabb3>(items == null ? new List<Aabb3>() : new List<Aabb3>(items));
        }

        private static ReadOnlyCollection<T> CopyUnique<T>(IReadOnlyList<T> items, Func<T, string> idOf, string paramName)
            where T : class
        {
            var list = new List<T>();
            if (items == null)
            {
                return new ReadOnlyCollection<T>(list);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in items)
            {
                if (item == null)
                {
                    throw new ArgumentException(paramName + " must not contain null", paramName);
                }

                if (!ids.Add(idOf(item)))
                {
                    throw new ArgumentException(paramName + " id '" + idOf(item) + "' is used twice", paramName);
                }

                list.Add(item);
            }

            return new ReadOnlyCollection<T>(list);
        }
    }
}

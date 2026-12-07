using System;
using System.Collections.Generic;
using System.Numerics;

namespace GameKit.World
{
    // 傾かない箱を並べて WorldMap を組む。当たりの Id は置いた順の 0 からの通し番号にし、見た目の箱と当たりを Id で結べるようにする。
    public sealed class WorldMapBuilder
    {
        private readonly List<WorldCollider> _colliders = new List<WorldCollider>();

        public WorldMapBuilder(int layer)
        {
            if (layer < 0 || layer > 31)
            {
                throw new ArgumentOutOfRangeException(nameof(layer), layer, "layer must be 0-31");
            }

            Layer = layer;
        }

        public int Layer { get; }

        public int Count => _colliders.Count;

        public PlacedBox AddBox(int group, Vector3 center, Vector3 halfExtents)
        {
            var id = _colliders.Count;
            _colliders.Add(WorldCollider.Box(id, Layer, group, center, halfExtents, Quaternion.Identity));
            return new PlacedBox(id, center, halfExtents);
        }

        public PlacedBox AddBox(int group, Aabb3 box)
        {
            return AddBox(group, box.Center, box.HalfExtents);
        }

        // 組んだ後に足した箱は、前に返した WorldMap には入らない。
        public WorldMap Build()
        {
            return new WorldMap(_colliders);
        }
    }
}

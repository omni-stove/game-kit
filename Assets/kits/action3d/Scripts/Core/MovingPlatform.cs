using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace Action3D.Core
{
    // 決まった道を端から端まで往復する足場。道は足場の箱の中心が通る点の並び。
    public sealed class MovingPlatform
    {
        private readonly Vector3[] _path;
        private readonly MovingPlatformSpec _routeSpec;
        private PlatformRoute _route;

        public MovingPlatform(string id, Vector3 size, IReadOnlyList<Vector3> path, float speed)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("id must not be empty", nameof(id));
            }

            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            if (path.Count < 2)
            {
                throw new ArgumentException("path must have at least two points", nameof(path));
            }

            if (!WorldGeometry.IsFinite(size) || !(size.X > 0f && size.Y > 0f && size.Z > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(size), size, "size must be positive and finite on every axis");
            }

            Id = id.Trim();
            Size = size;
            Speed = SpecGuard.PositiveFinite(speed, nameof(speed));
            _path = new Vector3[path.Count];
            var length = 0f;
            for (var i = 0; i < path.Count; i++)
            {
                if (!WorldGeometry.IsFinite(path[i]))
                {
                    throw new ArgumentOutOfRangeException(nameof(path), path[i], "every point of path must be finite");
                }

                _path[i] = path[i];
                if (i > 0)
                {
                    length += Vector3.Distance(_path[i - 1], _path[i]);
                }
            }

            if (!(length > 0f) || float.IsInfinity(length))
            {
                throw new ArgumentException("path must have a positive finite length", nameof(path));
            }

            Length = length;

            // 端で待たずに折り返し、回さない。stages.json に書けるのは速さだけなので、残りは往復の足場の値で固める。
            _routeSpec = new MovingPlatformSpec(PlatformRouteKind.PingPong, Speed, 0f, 0f, true);
            Reset();
        }

        public string Id { get; }

        public Vector3 Size { get; }

        public float Speed { get; }

        // 道の端から端までの長さ。往復の 1 周はこの 2 倍。
        public float Length { get; }

        public Vector3 Center { get; private set; }

        public Aabb3 Box => Aabb3.FromCenter(Center, Size);

        // 最後の Step で動いた量。乗っている体をこれだけ運ぶ。
        public Vector3 LastDelta { get; private set; }

        public void Step(float seconds)
        {
            var dt = SpecGuard.NonNegativeFinite(seconds, nameof(seconds));
            var before = Center;
            _route.Step(dt);
            Center = _route.Position;
            LastDelta = Center - before;
        }

        public void Reset()
        {
            _route = new PlatformRoute(_path, _routeSpec);
            Center = _route.Position;
            LastDelta = Vector3.Zero;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace Action3D.Core
{
    // 決まった道を端から端まで往復する足場。道は足場の箱の中心が通る点の並び。
    public sealed class MovingPlatform
    {
        private readonly Vector3[] _path;
        private readonly float[] _segmentLengths;
        private float _distance;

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

            if (!Aabb.IsFinite(size) || !(size.X > 0f && size.Y > 0f && size.Z > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(size), size, "size must be positive and finite on every axis");
            }

            Id = id.Trim();
            Size = size;
            Speed = SpecGuard.PositiveFinite(speed, nameof(speed));
            _path = new Vector3[path.Count];
            _segmentLengths = new float[path.Count - 1];
            var length = 0f;
            for (var i = 0; i < path.Count; i++)
            {
                if (!Aabb.IsFinite(path[i]))
                {
                    throw new ArgumentOutOfRangeException(nameof(path), path[i], "every point of path must be finite");
                }

                _path[i] = path[i];
                if (i > 0)
                {
                    _segmentLengths[i - 1] = Vector3.Distance(_path[i - 1], _path[i]);
                    length += _segmentLengths[i - 1];
                }
            }

            if (!(length > 0f) || float.IsInfinity(length))
            {
                throw new ArgumentException("path must have a positive finite length", nameof(path));
            }

            Length = length;
            Center = _path[0];
        }

        public string Id { get; }

        public Vector3 Size { get; }

        public float Speed { get; }

        // 道の端から端までの長さ。往復の 1 周はこの 2 倍。
        public float Length { get; }

        public Vector3 Center { get; private set; }

        public Aabb Box => Aabb.FromCenter(Center, Size);

        // 最後の Step で動いた量。乗っている体をこれだけ運ぶ。
        public Vector3 LastDelta { get; private set; }

        public void Step(float seconds)
        {
            var dt = SpecGuard.NonNegativeFinite(seconds, nameof(seconds));
            var before = Center;

            // 足した道のりから位置を出し直すのは、速さ × 刻みを位置に積むと往復を重ねるうちに端がずれていくため。
            _distance = (float)((_distance + ((double)Speed * dt)) % (2.0 * Length));
            Center = PositionAt(_distance);
            LastDelta = Center - before;
        }

        public void Reset()
        {
            _distance = 0f;
            Center = _path[0];
            LastDelta = Vector3.Zero;
        }

        // 往復の 1 周の中の道のりを、道の上の位置に直す。後半は帰り道として端から戻る。
        public Vector3 PositionAt(float distance)
        {
            var loop = 2.0 * Length;
            var d = distance % loop;
            if (d < 0.0)
            {
                d += loop;
            }

            if (d > Length)
            {
                d = loop - d;
            }

            for (var i = 0; i < _segmentLengths.Length; i++)
            {
                var length = _segmentLengths[i];
                if (d <= length)
                {
                    return length > 0f ? Vector3.Lerp(_path[i], _path[i + 1], (float)(d / length)) : _path[i];
                }

                d -= length;
            }

            return _path[_path.Length - 1];
        }
    }
}

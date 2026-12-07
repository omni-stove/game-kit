using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace Action3D.Core
{
    // 自機が当たる箱・動く足場・チェックポイントと、落ちたら始め直す高さ。坂は持たず、当たりはすべて回らない箱にする。
    public sealed class Stage
    {
        private readonly Aabb3[] _blocks;
        private readonly MovingPlatform[] _platforms;
        private readonly Checkpoint[] _checkpoints;

        public Stage(
            IReadOnlyList<Aabb3> blocks, IReadOnlyList<MovingPlatform> platforms, IReadOnlyList<Checkpoint> checkpoints, Vector3 start, float fallLimit)
        {
            if (!WorldGeometry.IsFinite(start))
            {
                throw new ArgumentOutOfRangeException(nameof(start), start, "start must be finite");
            }

            if (float.IsNaN(fallLimit) || float.IsInfinity(fallLimit))
            {
                throw new ArgumentOutOfRangeException(nameof(fallLimit), fallLimit, "fallLimit must be finite");
            }

            // 始め直す位置が下限より下だと、始め直したその刻みでまた落ちたことになり、抜け出せなくなる。
            if (!(start.Y > fallLimit))
            {
                throw new ArgumentOutOfRangeException(nameof(start), start, "start must be above fallLimit");
            }

            _blocks = Copy(blocks, nameof(blocks));
            _platforms = Copy(platforms, nameof(platforms));
            _checkpoints = Copy(checkpoints, nameof(checkpoints));

            var platformIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var platform in _platforms)
            {
                if (!platformIds.Add(platform.Id))
                {
                    throw new ArgumentException("platform id '" + platform.Id + "' is used twice", nameof(platforms));
                }
            }

            var checkpointIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var checkpoint in _checkpoints)
            {
                if (!checkpointIds.Add(checkpoint.Id))
                {
                    throw new ArgumentException("checkpoint id '" + checkpoint.Id + "' is used twice", nameof(checkpoints));
                }

                if (!(checkpoint.Respawn.Y > fallLimit))
                {
                    throw new ArgumentOutOfRangeException(nameof(checkpoints), checkpoint.Respawn, "checkpoint '" + checkpoint.Id + "' must respawn above fallLimit");
                }
            }

            Start = start;
            FallLimit = fallLimit;
        }

        public IReadOnlyList<Aabb3> Blocks => _blocks;

        public IReadOnlyList<MovingPlatform> Platforms => _platforms;

        public IReadOnlyList<Checkpoint> Checkpoints => _checkpoints;

        // まだどのチェックポイントにも触れていないときに始め直す、足元の位置。
        public Vector3 Start { get; }

        // 足元がこれより下に落ちたら始め直す。
        public float FallLimit { get; }

        public Checkpoint FindCheckpoint(string id)
        {
            foreach (var checkpoint in _checkpoints)
            {
                if (string.Equals(checkpoint.Id, id, StringComparison.Ordinal))
                {
                    return checkpoint;
                }
            }

            return null;
        }

        // 動く足場を seconds だけ進める。体を動かす前に呼び、足場の動いた量で乗っている体を運ぶ。
        public void Step(float seconds)
        {
            var dt = SpecGuard.NonNegativeFinite(seconds, nameof(seconds));
            foreach (var platform in _platforms)
            {
                platform.Step(dt);
            }
        }

        public void Reset()
        {
            foreach (var platform in _platforms)
            {
                platform.Reset();
            }
        }

        private static T[] Copy<T>(IReadOnlyList<T> items, string paramName)
        {
            if (items == null)
            {
                return Array.Empty<T>();
            }

            var copy = new T[items.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                if (items[i] == null)
                {
                    throw new ArgumentException(paramName + " must not contain null", paramName);
                }

                copy[i] = items[i];
            }

            return copy;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Numerics;
using GameKit.Core;

namespace Shmup.Core
{
    // ステージに出す 1 体。at 秒に path の最初の点へ現れ、点を結ぶ線を順にたどる。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class SpawnSpec
    {
        public SpawnSpec(float at, string enemyId, IEnumerable<Vector2> path)
        {
            At = SpecGuard.NonNegativeFinite(at, nameof(at));
            EnemyId = SpecGuard.ReferenceId(enemyId);
            if (EnemyId.Length == 0)
            {
                throw new ArgumentException("enemyId must not be empty", nameof(enemyId));
            }

            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            var points = new List<Vector2>();
            foreach (var point in path)
            {
                if (!IsFinite(point.X) || !IsFinite(point.Y))
                {
                    throw new ArgumentException("path points must be finite numbers", nameof(path));
                }

                points.Add(point);
            }

            if (points.Count == 0)
            {
                throw new ArgumentException("path needs at least one point", nameof(path));
            }

            Path = new ReadOnlyCollection<Vector2>(points);
        }

        public float At { get; }

        public string EnemyId { get; }

        public IReadOnlyList<Vector2> Path { get; }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}

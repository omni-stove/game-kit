using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace Action3D.Core
{
    // ステージに置いた敵。At は足元の位置で、巡回は At から patrol の点を順にたどり、端で折り返す。点の高さは使わない。
    public sealed class PlacedEnemySpec
    {
        public PlacedEnemySpec(string id, string kind, Vector3 at, IReadOnlyList<Vector3> patrol = null)
        {
            if (!WorldGeometry.IsFinite(at))
            {
                throw new ArgumentOutOfRangeException(nameof(at), at, "at must be finite");
            }

            Id = SpecLists.Id(id, nameof(id));
            Kind = SpecLists.Id(kind, nameof(kind));
            At = at;
            var route = new List<Vector3> { at };
            if (patrol != null)
            {
                foreach (var point in patrol)
                {
                    if (!WorldGeometry.IsFinite(point))
                    {
                        throw new ArgumentOutOfRangeException(nameof(patrol), point, "every point of patrol must be finite");
                    }

                    route.Add(point);
                }
            }

            Route = new ReadOnlyCollection<Vector3>(route);
        }

        public string Id { get; }

        // 敵の種類 (EnemySpec) の Id。
        public string Kind { get; }

        public Vector3 At { get; }

        // At を先頭にした巡回の点。
        public IReadOnlyList<Vector3> Route { get; }
    }
}

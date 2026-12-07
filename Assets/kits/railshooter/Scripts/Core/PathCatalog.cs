using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace RailShooter.Core
{
    public sealed class PathCatalog
    {
        public const string OpeningId = "opening";

        private readonly IdTable<RailPath> _table;

        public PathCatalog(IEnumerable<RailPath> paths)
        {
            if (paths == null)
            {
                throw new ArgumentNullException(nameof(paths));
            }

            _table = new IdTable<RailPath>(new List<RailPath>(paths), path => path.Id, nameof(paths), allowEmpty: true);
        }

        // paths.json が見つからないか読めないときに使う。同梱の paths.json と同じ中身にし、JSON を消しても飛ぶ道筋が変わらないようにする。
        public static PathCatalog Default { get; } = new PathCatalog(new[]
        {
            new RailPath(
                OpeningId,
                new[]
                {
                    new Vector3(0f, 0f, 0f),
                    new Vector3(0f, 0f, 120f),
                    new Vector3(40f, 10f, 220f),
                    new Vector3(40f, 10f, 340f),
                    new Vector3(0f, 0f, 440f),
                    new Vector3(0f, 0f, 560f),
                },
                new[] { 20f, 16f, 24f, 16f, 20f }),
        });

        public IReadOnlyList<RailPath> Paths => _table.Items;

        public bool Contains(string id)
        {
            return _table.Contains(id);
        }

        public RailPath Find(string id)
        {
            return _table.Find(id);
        }
    }
}

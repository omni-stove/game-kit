using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Numerics;

namespace RailShooter.Core
{
    public sealed class PathCatalog
    {
        public const string OpeningId = "opening";

        private readonly Dictionary<string, RailPath> _byId = new Dictionary<string, RailPath>(StringComparer.Ordinal);

        public PathCatalog(IEnumerable<RailPath> paths)
        {
            if (paths == null)
            {
                throw new ArgumentNullException(nameof(paths));
            }

            var list = new List<RailPath>();
            foreach (var path in paths)
            {
                if (path == null)
                {
                    throw new ArgumentException("paths must not contain null", nameof(paths));
                }

                if (!_byId.TryAdd(path.Id, path))
                {
                    throw new ArgumentException("path id '" + path.Id + "' is used by more than one path", nameof(paths));
                }

                list.Add(path);
            }

            Paths = new ReadOnlyCollection<RailPath>(list);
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

        public IReadOnlyList<RailPath> Paths { get; }

        public bool Contains(string id)
        {
            return id != null && _byId.ContainsKey(id);
        }

        public RailPath Find(string id)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (!_byId.TryGetValue(id, out var path))
            {
                throw new ArgumentOutOfRangeException(nameof(id), id, "no path with this id");
            }

            return path;
        }
    }
}

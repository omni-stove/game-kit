using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rhythm.Core
{
    public sealed class SongCatalog
    {
        public const string DemoId = "demo";

        private readonly IdTable<SongSpec> _table;

        // 曲の無い一覧は選べる曲が無く遊べないので断る。
        public SongCatalog(IEnumerable<SongSpec> songs)
        {
            if (songs == null)
            {
                throw new ArgumentNullException(nameof(songs));
            }

            _table = new IdTable<SongSpec>(new List<SongSpec>(songs), song => song.Id, "songs", false, nameof(songs));
        }

        public static SongCatalog Default { get; } = new SongCatalog(new[]
        {
            new SongSpec(DemoId, "song.demo", "chart.demo", 1, "rhythm.song.demo"),
        });

        public IReadOnlyList<SongSpec> Songs => _table.Items;

        public bool Contains(string id)
        {
            return _table.Contains(id);
        }

        public SongSpec Find(string id)
        {
            return _table.Find(id);
        }

        public bool TryFind(string id, out SongSpec song)
        {
            return _table.TryFind(id, out song);
        }
    }
}

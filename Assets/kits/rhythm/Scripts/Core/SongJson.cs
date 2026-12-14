using System.Collections.Generic;
using GameKit.Core;

namespace Rhythm.Core
{
    public static class SongJson
    {
        public const string ResourcePath = "Rhythm/songs";

        public const string SongsItem = "songs";

        public const string IdItem = SpecJsonReader.IdItem;
        public const string AudioIdItem = "audioId";
        public const string ChartIdItem = "chartId";
        public const string DifficultyItem = "difficulty";
        public const string NameKeyItem = "nameKey";

        private const string _kind = "rhythm song JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { SongsItem };

        public static IReadOnlyList<string> SongItemNames { get; } = new[] { IdItem, AudioIdItem, ChartIdItem, DifficultyItem, NameKeyItem };

        // songs を書かなければ既定の曲を使う。空の配列は選べる曲が無いので SongCatalog が断る。
        public static SongCatalog Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var songs = SpecJsonReader.ReadUniqueList(fields, SongsItem, SongItemNames, ReadSong, song => song.Id, "song", MissingList.UseDefault);
                return songs == null ? SongCatalog.Default : SpecJsonReader.Build(fields, ItemNames, () => new SongCatalog(songs));
            });
        }

        private static SongSpec ReadSong(ServerDataJson.Fields fields)
        {
            return new SongSpec(
                SpecJsonReader.RequireText(fields, IdItem),
                SpecJsonReader.RequireText(fields, AudioIdItem),
                SpecJsonReader.RequireText(fields, ChartIdItem),
                fields.ReadInt(DifficultyItem, SongSpec.DefaultDifficulty),
                fields.ReadString(NameKeyItem, null));
        }
    }
}

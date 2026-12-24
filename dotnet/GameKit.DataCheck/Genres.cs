using System;
using System.Collections.Generic;

namespace GameKit.DataCheck
{
    // shooter はデータをゲームごとのアセットから読み、Resources の JSON の組を持たないので入れない。
    public static class Genres
    {
        public static IReadOnlyList<Genre> All { get; } = Array.AsReadOnly(new Genre[]
        {
            new Action3DGenre(),
            new AdvGenre(),
            new BrawlerGenre(),
            new PlatformerGenre(),
            new RailShooterGenre(),
            new RhythmGenre(),
            new RpgGenre(),
            new RtsGenre(),
            new ShmupGenre(),
            new TacticsGenre(),
            new TopDownGenre(),
        });

        public static string Names => string.Join(", ", NameList());

        public static Genre Find(string name)
        {
            foreach (var genre in All)
            {
                if (string.Equals(genre.Name, name, StringComparison.Ordinal))
                {
                    return genre;
                }
            }

            return null;
        }

        private static List<string> NameList()
        {
            var names = new List<string>();
            foreach (var genre in All)
            {
                names.Add(genre.Name);
            }

            return names;
        }
    }
}

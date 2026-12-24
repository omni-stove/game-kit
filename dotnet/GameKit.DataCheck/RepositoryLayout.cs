using System;
using System.Collections.Generic;
using System.IO;

namespace GameKit.DataCheck
{
    // 引数が無いときに調べる、このリポジトリのキットの Resources とデモの Resources。
    public static class RepositoryLayout
    {
        public const string SamplesFolder = "Samples~";
        public const string ResourcesFolder = "Resources";

        // start から上へたどり、Assets/kits を持つフォルダを返す。無ければ null。
        public static string FindRoot(string start)
        {
            if (string.IsNullOrEmpty(start))
            {
                throw new ArgumentException("the start folder must not be empty", nameof(start));
            }

            for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
            {
                if (Directory.Exists(KitsFolder(directory.FullName)))
                {
                    return directory.FullName;
                }
            }

            return null;
        }

        // キットの Resources/<ResourceFolder> と、キットのサンプルの Resources の下のフォルダを、キットごとに名前の順で並べる。
        // サンプルのフォルダの名前 (TopDownDemo など) は書き並べず、置いてあるものを拾う。デモを足したり名前を変えたりしても、ここを直さずに済むようにするため。
        public static IReadOnlyList<CheckTarget> Targets(string root)
        {
            if (string.IsNullOrEmpty(root))
            {
                throw new ArgumentException("the repository root must not be empty", nameof(root));
            }

            var targets = new List<CheckTarget>();
            foreach (var genre in Genres.All)
            {
                var kit = Path.Combine(KitsFolder(root), genre.Name);
                targets.Add(new CheckTarget(genre, Path.Combine(kit, ResourcesFolder, genre.ResourceFolder)));

                var samples = Path.Combine(kit, SamplesFolder);
                foreach (var sample in SortedDirectories(samples))
                {
                    foreach (var folder in SortedDirectories(Path.Combine(sample, ResourcesFolder)))
                    {
                        targets.Add(new CheckTarget(genre, folder));
                    }
                }
            }

            return targets;
        }

        public static string KitsFolder(string root)
        {
            return Path.Combine(root, "Assets", "kits");
        }

        private static string[] SortedDirectories(string folder)
        {
            if (!Directory.Exists(folder))
            {
                return Array.Empty<string>();
            }

            var directories = Directory.GetDirectories(folder);
            Array.Sort(directories, StringComparer.Ordinal);
            return directories;
        }
    }
}

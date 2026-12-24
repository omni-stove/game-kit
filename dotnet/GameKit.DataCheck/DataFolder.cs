using System;
using System.Collections.Generic;
using System.IO;
using GameKit.Core;

namespace GameKit.DataCheck
{
    // 調べるフォルダから読み手に渡す ContentSource を作る。フォルダに無いファイルは Play と同じくキットのファイルで埋め、それも無ければ中身の無い ContentSource にする。
    public sealed class DataFolder
    {
        public const string JsonExtension = ".json";

        private readonly Dictionary<string, ContentSource> _sources = new Dictionary<string, ContentSource>(StringComparer.Ordinal);
        private readonly List<string> _missing = new List<string>();
        private readonly KitFiles _kitFiles;
        private readonly CheckReport _report;
        private readonly string _displayRoot;

        // displayRoot は誤りの文に出すパスを短くする基点。フォルダがその下に無ければ、パスをそのまま出す。
        public DataFolder(string path, string kit, string resourceFolder, KitFiles kitFiles, CheckReport report, string displayRoot)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("the folder must not be empty", nameof(path));
            }

            if (string.IsNullOrEmpty(kit))
            {
                throw new ArgumentException("the kit folder name must not be empty", nameof(kit));
            }

            if (string.IsNullOrEmpty(resourceFolder))
            {
                throw new ArgumentException("the kit's Resources folder must not be empty", nameof(resourceFolder));
            }

            Path = path;
            Kit = kit;
            ResourceFolder = resourceFolder;
            _kitFiles = kitFiles ?? throw new ArgumentNullException(nameof(kitFiles));
            _report = report ?? throw new ArgumentNullException(nameof(report));
            _displayRoot = displayRoot;
        }

        public string Path { get; }

        public string Kit { get; }

        public string ResourceFolder { get; }

        // file は拡張子を除いた、フォルダからの / 区切りのパス (tuning、Charts/chart.demo)。同じファイルを何度引いても知らせは 1 度だけ出す。
        public ContentSource Source(string file)
        {
            if (string.IsNullOrEmpty(file))
            {
                throw new ArgumentException("the file must not be empty", nameof(file));
            }

            if (!_sources.TryGetValue(file, out var source))
            {
                source = Find(file);
                _sources[file] = source;
            }

            return source;
        }

        // 読み手は見つからないファイルも problems に 1 行残すが、それは Source で知らせたので誤りに数えない。
        public bool IsMissingLine(string tag, string line)
        {
            foreach (var name in _missing)
            {
                if (string.Equals(line, ContentLog.SourceMissing(tag, name), StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        // フォルダの直下にある JSON の名前 (拡張子を除く) を名前の順に返す。
        public IReadOnlyList<string> JsonFiles()
        {
            var names = new List<string>();
            foreach (var file in Directory.GetFiles(Path, "*" + JsonExtension))
            {
                names.Add(System.IO.Path.GetFileNameWithoutExtension(file));
            }

            names.Sort(StringComparer.Ordinal);
            return names;
        }

        public bool Has(string file)
        {
            return File.Exists(FullPathOf(file));
        }

        public string DisplayNameOf(string file)
        {
            return Display(FullPathOf(file));
        }

        public string Display(string path)
        {
            return PathDisplay.Of(_displayRoot, path);
        }

        private string FullPathOf(string file)
        {
            return System.IO.Path.Combine(Path, file.Replace('/', System.IO.Path.DirectorySeparatorChar) + JsonExtension);
        }

        private ContentSource Find(string file)
        {
            var name = DisplayNameOf(file);
            var path = FullPathOf(file);
            if (File.Exists(path))
            {
                return new ContentSource(File.ReadAllText(path), name);
            }

            var kitPath = ResourceFolder + "/" + file + JsonExtension;
            if (_kitFiles.TryGet(Kit, kitPath, out var text))
            {
                _report.Note(name + ": not in the folder; reading the kit's Resources/" + kitPath + " instead, as Play does");
                return new ContentSource(text, "Resources/" + kitPath);
            }

            _report.Note(name + ": not in the folder nor in the kit's Resources/" + ResourceFolder + "; the game goes on without it");
            _missing.Add(name);
            return new ContentSource(null, name);
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;

namespace GameKit.DataCheck
{
    // フォルダに無いファイルを埋めるキットの JSON。キットのフォルダの名前と Resources からのパス (topdown と TopDown/tuning.json) で引く。
    public sealed class KitFiles
    {
        public const string ResourcePrefix = "kits/";

        private readonly Dictionary<string, string> _texts;

        // texts の鍵は "<キットのフォルダ>/<Resources からのパス>"。
        public KitFiles(IReadOnlyDictionary<string, string> texts)
        {
            if (texts == null)
            {
                throw new ArgumentNullException(nameof(texts));
            }

            _texts = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in texts)
            {
                _texts[Normalize(pair.Key)] = pair.Value ?? throw new ArgumentException("a kit file must have its text", nameof(texts));
            }
        }

        public static KitFiles Embedded { get; } = LoadEmbedded();

        public static KitFiles None { get; } = new KitFiles(new Dictionary<string, string>());

        public bool TryGet(string kit, string path, out string text)
        {
            if (string.IsNullOrEmpty(kit))
            {
                throw new ArgumentException("the kit folder name must not be empty", nameof(kit));
            }

            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("the path must not be empty", nameof(path));
            }

            return _texts.TryGetValue(kit + "/" + Normalize(path), out text);
        }

        // Windows の MSBuild は RecursiveDir を \ で区切って LogicalName に入れるので、/ にそろえて引く。
        private static string Normalize(string path)
        {
            return path.Replace('\\', '/');
        }

        private static KitFiles LoadEmbedded()
        {
            var assembly = typeof(KitFiles).Assembly;
            var texts = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var name in assembly.GetManifestResourceNames())
            {
                var key = Normalize(name);
                if (!key.StartsWith(ResourcePrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                using var stream = assembly.GetManifestResourceStream(name);
                using var reader = new StreamReader(stream);
                texts[key.Substring(ResourcePrefix.Length)] = reader.ReadToEnd();
            }

            return new KitFiles(texts);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // Resources の文の表と言語の一覧を読み、言語ごとに層を重ねた StringTable を作る。
    // フォルダーの名前と Resources の外の層はゲームごとに違うので、作る側が渡す。
    public sealed class TextTableLoader
    {
        public const string DefaultLogTag = "[Localization]";

        // ドメインの再読み込みを切っているので、作られた読み込み役を覚えておき、Play の開始時に ResetOnPlay でまとめて読み直させる。
        // 覚えた物が読み込み役を生かし続けないよう、弱い参照で持つ。
        private static readonly List<WeakReference<TextTableLoader>> _loaders = new List<WeakReference<TextTableLoader>>();

        private readonly Dictionary<GameLanguage, StringTable> _tables = new Dictionary<GameLanguage, StringTable>();
        private readonly Func<GameLanguage, IReadOnlyList<KeyValuePair<string, string>>> _contentLayers;
        private GameLanguageList _languageList;

        public TextTableLoader(
            string resourceFolder,
            string layerFolder,
            string languageListFolder,
            GameLanguage fallbackLanguage,
            Func<GameLanguage, IReadOnlyList<KeyValuePair<string, string>>> contentLayers = null,
            string logTag = DefaultLogTag)
        {
            ResourceFolder = RequireFolder(resourceFolder, nameof(resourceFolder));
            LayerFolder = RequireFolder(layerFolder, nameof(layerFolder));
            LanguageListFolder = RequireFolder(languageListFolder, nameof(languageListFolder));
            _ = GameLanguages.Code(fallbackLanguage);
            FallbackLanguage = fallbackLanguage;
            _contentLayers = contentLayers;
            LogTag = logTag ?? throw new ArgumentNullException(nameof(logTag));
            Register(this);
        }

        public string ResourceFolder { get; }

        public string LayerFolder { get; }

        public string LanguageListFolder { get; }

        public GameLanguage FallbackLanguage { get; }

        public string LogTag { get; }

        public GameLanguageList LanguageList => _languageList ??= LoadLanguageList(ReadLanguageLists);

        public string ResourcePathOf(GameLanguage language)
        {
            return ResourceFolder + "/" + GameLanguages.Code(language);
        }

        public string LayerFolderOf(GameLanguage language)
        {
            return LayerFolder + "/" + GameLanguages.Code(language);
        }

        // GameLanguages を引く前に呼ぶ。InitializeOnLoad の順は決まらないので、ほかのクラスの読み込み時に保存した設定を読んでも
        // Resources の一覧で言語コードを確かめられるようにする。テストが差し替えた引き先は外さない。
        public void EnsureLanguageList()
        {
            if (GameLanguages.Source == null)
            {
                GameLanguages.Use(() => LanguageList);
            }
        }

        public GameLanguage SystemDefault()
        {
            return FromSystemLanguage(Application.systemLanguage);
        }

        public GameLanguage FromSystemLanguage(SystemLanguage system)
        {
            EnsureLanguageList();
            return GameLanguages.Current.ForSystemLanguage(system.ToString());
        }

        // 一覧を 1 つのファイルでなくフォルダーにして中の TextAsset を重ねるのは、利用側が自分の Resources に別の名前のファイルを置いて言語を足せるようにするため。
        public IReadOnlyList<KeyValuePair<string, string>> ReadLanguageLists()
        {
            return ReadFolder(LanguageListFolder);
        }

        // Unity の SystemLanguage に無い OS の言語の名前はどの OS にも合わないので、警告を出す。
        public GameLanguageList LoadLanguageList(Func<IReadOnlyList<KeyValuePair<string, string>>> read)
        {
            if (read == null)
            {
                throw new ArgumentNullException(nameof(read));
            }

            Action<string> warn = message => Debug.LogWarning($"{LogTag} {message}");
            if (!GameLanguageList.TryRead(read() ?? Array.Empty<KeyValuePair<string, string>>(), warn, out var list, out var error))
            {
                var builtIn = GameLanguageList.BuiltIn;
                Debug.LogError(
                    $"{LogTag} {error} in Resources/{LanguageListFolder}/; using {string.Join(", ", builtIn.Languages.Select(l => l.Code))} instead");
                return builtIn;
            }

            foreach (var entry in list.Entries)
            {
                foreach (var system in entry.SystemLanguages)
                {
                    if (!Enum.TryParse<SystemLanguage>(system, false, out var parsed) || parsed.ToString() != system)
                    {
                        warn($"{entry.Language.Code}: '{system}' is not a UnityEngine.SystemLanguage name, so no system matches it");
                    }
                }
            }

            return list;
        }

        public StringTable TableOf(GameLanguage language)
        {
            if (!_tables.TryGetValue(language, out var table))
            {
                table = Build(language, ReadResources);
                _tables[language] = table;
            }

            return table;
        }

        // 言語を分けない 1 枚の表を読む。strings が null なら null を返す。読めなければ誤りをログに出して null を返し、キーをそのまま見せる。
        public static StringTable LoadSingle(TextAsset strings, string logTag)
        {
            if (logTag == null)
            {
                throw new ArgumentNullException(nameof(logTag));
            }

            if (strings == null)
            {
                return null;
            }

            if (StringTable.TryParse(strings.text, message => Debug.LogWarning(logTag + " " + message), out var table, out var error))
            {
                return table;
            }

            Debug.LogError(KitLog.StringsRejected(logTag, strings.name, error));
            return null;
        }

        public void Reload()
        {
            _tables.Clear();
            _languageList = null;
        }

        public StringTable Build(GameLanguage language, Func<GameLanguage, IReadOnlyList<KeyValuePair<string, string>>> read)
        {
            if (read == null)
            {
                throw new ArgumentNullException(nameof(read));
            }

            var code = GameLanguages.Code(language);
            // 代わりの言語の文を出すときは、その文の言語の複数形と書式を使う。
            if (language != FallbackLanguage)
            {
                if (TryCompose(language, read(language), false, out var table, out var problem))
                {
                    return table;
                }

                Debug.LogWarning($"{LogTag} {code}: {problem}; using {GameLanguages.Code(FallbackLanguage)} instead");
            }

            var fallbackCode = GameLanguages.Code(FallbackLanguage);
            if (TryCompose(FallbackLanguage, read(FallbackLanguage), true, out var fallback, out var fallbackProblem))
            {
                return fallback;
            }

            Debug.LogError($"{LogTag} {fallbackCode}: {fallbackProblem}; showing the keys instead");
            return new StringTable(Array.Empty<KeyValuePair<string, string>>(), WarnFor(fallbackCode), GameLanguages.Rules(FallbackLanguage));
        }

        public IReadOnlyList<KeyValuePair<string, string>> ReadResources(GameLanguage language)
        {
            var layers = new List<KeyValuePair<string, string>>();
            var path = ResourcePathOf(language);
            var single = Resources.Load<TextAsset>(path);
            if (single != null)
            {
                layers.Add(new KeyValuePair<string, string>($"Resources/{path}.json", single.text));
            }

            layers.AddRange(ReadLayers(language));
            return layers;
        }

        // Resources の層の後に外から渡された層を重ねるので、同じキーは外の層が勝つ。
        public IReadOnlyList<KeyValuePair<string, string>> ReadLayers(GameLanguage language)
        {
            var layers = ReadFolder(LayerFolderOf(language));
            if (_contentLayers != null)
            {
                layers.AddRange(_contentLayers(language) ?? Array.Empty<KeyValuePair<string, string>>());
            }

            return layers;
        }

        public IReadOnlyList<GameLanguage> AvailableLanguages()
        {
            EnsureLanguageList();
            return AvailableLanguages(ReadLayers);
        }

        public static IReadOnlyList<GameLanguage> AvailableLanguages(Func<GameLanguage, IReadOnlyList<KeyValuePair<string, string>>> readLayers)
        {
            if (readLayers == null)
            {
                throw new ArgumentNullException(nameof(readLayers));
            }

            // Resources はフォルダーの一覧を返さないので、知っている言語コードのフォルダーごとに中身があるかを見る。
            var available = new List<GameLanguage>();
            foreach (var language in GameLanguages.All)
            {
                var layers = readLayers(language);
                if (layers != null && layers.Count > 0)
                {
                    available.Add(language);
                }
            }

            return available;
        }

        private static List<KeyValuePair<string, string>> ReadFolder(string folder)
        {
            return Resources.LoadAll<TextAsset>(folder)
                .OrderBy(a => a.name, StringComparer.Ordinal)
                .Select(a => new KeyValuePair<string, string>($"Resources/{folder}/{a.name}", a.text))
                .ToList();
        }

        private bool TryCompose(
            GameLanguage language,
            IReadOnlyList<KeyValuePair<string, string>> layers,
            bool skipBroken,
            out StringTable table,
            out string problem)
        {
            var code = GameLanguages.Code(language);
            table = null;
            problem = null;
            var parsed = new List<StringTable>();
            var anyBroken = false;
            foreach (var layer in layers ?? Array.Empty<KeyValuePair<string, string>>())
            {
                string error;
                if (layer.Value == null)
                {
                    error = "the text is missing";
                }
                else if (StringTable.TryParse(layer.Value, null, out var one, out error))
                {
                    parsed.Add(one);
                    continue;
                }

                problem = $"strings '{layer.Key}' could not be read: {error}";
                if (!skipBroken)
                {
                    return false;
                }

                anyBroken = true;
                Debug.LogError($"{LogTag} {code}: {problem}; skipping it");
            }

            if (parsed.Count == 0)
            {
                problem = anyBroken
                    ? "none of the strings could be read"
                    : $"no strings were found at Resources/{ResourceFolder}/{code}.json or in Resources/{LayerFolder}/{code}/";
                return false;
            }

            table = StringTable.Merge(parsed, WarnFor(code), GameLanguages.Rules(language));
            return true;
        }

        private Action<string> WarnFor(string code)
        {
            return message => Debug.LogWarning($"{LogTag} {code}: {message}");
        }

        private static string RequireFolder(string folder, string name)
        {
            if (folder == null)
            {
                throw new ArgumentNullException(name);
            }

            if (folder.Trim().Length == 0)
            {
                throw new ArgumentException("folder must not be empty", name);
            }

            return folder;
        }

        private static void Register(TextTableLoader loader)
        {
            _loaders.RemoveAll(reference => !reference.TryGetTarget(out _));
            _loaders.Add(new WeakReference<TextTableLoader>(loader));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            _loaders.RemoveAll(reference => !reference.TryGetTarget(out _));
            foreach (var reference in _loaders)
            {
                if (reference.TryGetTarget(out var loader))
                {
                    loader.Reload();
                }
            }
        }
    }
}

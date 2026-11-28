using System;
using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    // 表の読み込みは GameKit.Runtime の TextTableLoader がし、ここはサンプルのフォルダーと LocalizationContent を渡して今の言語を持つ入り口。
    public static class Localizer
    {
        public const string LogTag = TextTableLoader.DefaultLogTag;

        public const string ResourceFolder = "Strings";

        public const string LayerFolder = "Localization";

        // 一覧を 1 つのファイルでなくフォルダーにして中の TextAsset を重ねるのは、利用側が自分の Resources に別の名前のファイルを置いて言語を足せるようにするため。
        public const string LanguageListFolder = LayerFolder + "/Languages";

        public static readonly GameLanguage FallbackLanguage = GameLanguage.Japanese;

        public const string NativeNameKey = "settings.language.name";

        // FallbackLanguage より後に置くのは、静的フィールドが書いた順に初期化されるため。
        private static readonly TextTableLoader _loader = new TextTableLoader(
            ResourceFolder,
            LayerFolder,
            LanguageListFolder,
            FallbackLanguage,
            language => ReadContentLayers(LocalizationContent.Current, language),
            LogTag);

        // ドメインの再読み込みを切っているので、Play の開始時に ResetOnPlay で戻す。表と一覧は TextTableLoader が自分で戻す。
        private static GameLanguage? _language;

        public static event Action<GameLanguage> Changed;

        public static TextTableLoader Loader => _loader;

        public static GameLanguage Language => _language ??= NewStore().Load();

        public static string ResourcePathOf(GameLanguage language)
        {
            return _loader.ResourcePathOf(language);
        }

        public static string LayerFolderOf(GameLanguage language)
        {
            return _loader.LayerFolderOf(language);
        }

        public static GameLanguage SystemDefault()
        {
            return _loader.SystemDefault();
        }

        public static GameLanguage FromSystemLanguage(SystemLanguage system)
        {
            return _loader.FromSystemLanguage(system);
        }

        public static GameLanguageList LanguageList => _loader.LanguageList;

        public static IReadOnlyList<KeyValuePair<string, string>> ReadLanguageLists()
        {
            return _loader.ReadLanguageLists();
        }

        public static GameLanguageList LoadLanguageList(Func<IReadOnlyList<KeyValuePair<string, string>>> read)
        {
            return _loader.LoadLanguageList(read);
        }

        internal static void EnsureLanguageList()
        {
            _loader.EnsureLanguageList();
        }

        public static string Get(string key)
        {
            return TableOf(Language).Get(key);
        }

        public static string Format(string key, params object[] args)
        {
            return TableOf(Language).Format(key, args);
        }

        public static string Resolve(LocalizedText text)
        {
            return TableOf(Language).Resolve(text);
        }

        public static bool TryGet(string key, out string text)
        {
            var table = TableOf(Language);
            if (table.Contains(key))
            {
                text = table.Get(key);
                return true;
            }

            text = null;
            return false;
        }

        public static StringTable TableOf(GameLanguage language)
        {
            return _loader.TableOf(language);
        }

        // 前と同じ言語でも Changed を呼ぶのは、Resources から読み直した文を画面に出し直させるため。
        public static void SwitchTo(GameLanguage language, LanguagePreferenceStore store = null)
        {
            _ = GameLanguages.Code(language);
            Reload();
            _language = language;
            NotifyChanged(language);
            (store ?? NewStore()).Save(language);
        }

        public static void Apply(GameLanguage language)
        {
            _ = GameLanguages.Code(language);
            var previous = _language;
            _language = language;

            // 初めて決めたときは、まだ文字を引いた画面が無いので知らせない。
            if (previous.HasValue && previous.Value != language)
            {
                NotifyChanged(language);
            }
        }

        public static void Reload()
        {
            _loader.Reload();
        }

        public static StringTable Build(GameLanguage language, Func<GameLanguage, IReadOnlyList<KeyValuePair<string, string>>> read)
        {
            return _loader.Build(language, read);
        }

        public static IReadOnlyList<KeyValuePair<string, string>> ReadResources(GameLanguage language)
        {
            return _loader.ReadResources(language);
        }

        public static IReadOnlyList<KeyValuePair<string, string>> ReadLayers(GameLanguage language)
        {
            return _loader.ReadLayers(language);
        }

        public static IReadOnlyList<KeyValuePair<string, string>> ReadContentLayers(LocalizationContent content, GameLanguage language)
        {
            var code = GameLanguages.Code(language);
            if (content == null)
            {
                return Array.Empty<KeyValuePair<string, string>>();
            }

            return content.TextsFor(code)
                .Select(t => new KeyValuePair<string, string>($"LocalizationContent '{content.name}' {code}/{t.name}", t.text))
                .ToList();
        }

        public static IReadOnlyList<GameLanguage> AvailableLanguages()
        {
            return _loader.AvailableLanguages();
        }

        public static IReadOnlyList<GameLanguage> AvailableLanguages(Func<GameLanguage, IReadOnlyList<KeyValuePair<string, string>>> readLayers)
        {
            return TextTableLoader.AvailableLanguages(readLayers);
        }

        public static string NativeNameOf(GameLanguage language)
        {
            return NativeNameOf(language, ReadResources);
        }

        public static string NativeNameOf(GameLanguage language, Func<GameLanguage, IReadOnlyList<KeyValuePair<string, string>>> read)
        {
            if (read == null)
            {
                throw new ArgumentNullException(nameof(read));
            }

            var code = GameLanguages.Code(language);

            // TableOf は読めない言語を日本語の表で代えるので、それを引くと別の言語に「日本語」と出てしまう。
            string name = null;
            foreach (var layer in read(language) ?? Array.Empty<KeyValuePair<string, string>>())
            {
                if (layer.Value != null
                    && StringTable.TryParse(layer.Value, null, out var table, out _)
                    && table.Contains(NativeNameKey))
                {
                    name = table.Get(NativeNameKey);
                }
            }

            if (!string.IsNullOrWhiteSpace(name))
            {
                return name;
            }

            var fallback = GameLanguages.NativeName(language);
            Debug.LogWarning($"{LogTag} {code}: '{NativeNameKey}' was not found in the strings; showing '{fallback}' instead");
            return fallback;
        }

        private static LanguagePreferenceStore NewStore()
        {
            return new LanguagePreferenceStore(texts: _loader);
        }

        private static void NotifyChanged(GameLanguage language)
        {
            Debug.Log($"{LogTag} language is now {GameLanguages.Code(language)}");
            var handlers = Changed;
            if (handlers == null)
            {
                return;
            }

            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<GameLanguage>)handler)(language);
                }
                catch (Exception e)
                {
                    Debug.LogError($"{LogTag} a language change handler threw: {e.Message}");
                    Debug.LogException(e);
                }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            _language = null;
            Changed = null;
            UseForCore();
        }

        // 表が見つからない・壊れているという知らせを、最初の画面を開く前の起動時に出す。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void LoadOnPlay()
        {
            _ = TableOf(Language);
        }

        // 書式 (LoadoutFormat など) は Unity に依らないので、今の言語の表を GameText 越しに渡す。
        // Edit Mode (テストやエディター拡張) では Play の初期化が走らないので、エディターの読み込みでも渡す。
#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
#endif
        private static void UseForCore()
        {
            GameText.Use(CurrentTextSource);
            GameLanguages.Use(CurrentLanguageList);
        }

        // GameText に渡す既定の ITextSource。ゲームが別の引き先を使うときは GameText.Use で差し替える。
        public static ITextSource CurrentTextSource()
        {
            return TableOf(Language);
        }

        private static GameLanguageList CurrentLanguageList()
        {
            return LanguageList;
        }
    }
}

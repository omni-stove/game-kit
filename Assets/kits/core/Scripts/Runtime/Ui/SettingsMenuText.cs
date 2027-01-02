using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // ポーズと設定の画面の文を引く。ゲームの文の表を先に見て、無いキーは core の Resources にある既定の並びの文で引き、どちらにも無ければキーのまま出す。
    // ゲームの表を毎回関数で受けるのは、言語を切り替えた後の表を引くため。
    public sealed class SettingsMenuText : ITextSource
    {
        public const string ResourceFolder = "GameKitCore/Localization";
        public const string TableName = "settings-menu";
        public const string LogTag = SettingsMenuLog.Tag;

        // ドメインの再読み込みを切っているので、Play の開始時に ResetOnPlay で読み直す。
        private static readonly Dictionary<string, StringTable> _builtIn = new Dictionary<string, StringTable>(StringComparer.Ordinal);

        private readonly Func<ITextSource> _game;
        private readonly Func<GameLanguage> _language;

        // game と language は null でよい。game が null ならゲームの表を見ず、language が null なら FallbackLanguage の既定の文を引く。
        public SettingsMenuText(Func<ITextSource> game, Func<GameLanguage> language)
        {
            _game = game;
            _language = language;
        }

        // 既定の文の無い言語を選んだときに出す言語。
        public static GameLanguage FallbackLanguage => GameLanguage.English;

        public ITextSource Game => _game?.Invoke();

        public GameLanguage Language
        {
            get
            {
                var language = _language != null ? _language() : FallbackLanguage;
                return language.IsDefined ? language : FallbackLanguage;
            }
        }

        public StringTable BuiltInTable => BuiltIn(Language);

        public static string ResourcePathOf(GameLanguage language)
        {
            if (!language.IsDefined)
            {
                throw new ArgumentException("the language has no code", nameof(language));
            }

            return ResourceFolder + "/" + language.Code + "/" + TableName;
        }

        // 既定の並びの文言キーの文。その言語の表が無ければ FallbackLanguage の表を、それも無ければ空の表を返す。
        public static StringTable BuiltIn(GameLanguage language)
        {
            if (!language.IsDefined)
            {
                language = FallbackLanguage;
            }

            if (_builtIn.TryGetValue(language.Code, out var table))
            {
                return table;
            }

            table = Load(language) ?? (language == FallbackLanguage ? null : BuiltIn(FallbackLanguage)) ?? Empty();
            _builtIn[language.Code] = table;
            return table;
        }

        public bool Contains(string key)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            var game = Game;
            return (game != null && game.Contains(key)) || BuiltInTable.Contains(key);
        }

        public string Get(string key)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            var source = SourceOf(key);
            return source == null ? key : source.Get(key);
        }

        public string Format(string key, params object[] args)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            var source = SourceOf(key);
            return source == null ? key : source.Format(key, args);
        }

        public string FormatPlural(string key, PluralOperands count, params object[] args)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            var source = SourceOf(key);
            return source == null ? key : source.FormatPlural(key, count, args);
        }

        public string Resolve(LocalizedText text)
        {
            if (text.IsEmpty || text.IsLiteral)
            {
                return (Game ?? BuiltInTable).Resolve(text);
            }

            var source = SourceOf(text.Key);
            return source == null ? text.Key : source.Resolve(text);
        }

        // ゲームの表にも既定の表にも無いキーは、ゲームの表に渡して足りないキーの警告を出させる。表が無ければキーのまま返す。
        private ITextSource SourceOf(string key)
        {
            var game = Game;
            if (game != null && game.Contains(key))
            {
                return game;
            }

            var builtIn = BuiltInTable;
            return builtIn.Contains(key) ? builtIn : game;
        }

        private static StringTable Load(GameLanguage language)
        {
            var path = ResourcePathOf(language);
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null)
            {
                return null;
            }

            var code = language.Code;
            if (StringTable.TryParse(asset.text, message => Debug.LogWarning($"{LogTag} {code}: {message}"), out var table, out var error))
            {
                return table;
            }

            // 読めなくても画面は出し、キーのまま見せる。どのファイルが壊れているかをログに残す。
            Debug.LogError($"{LogTag} {code}: strings 'Resources/{path}.json' could not be read: {error}; showing the keys instead");
            return null;
        }

        private static StringTable Empty()
        {
            return new StringTable(Array.Empty<KeyValuePair<string, string>>());
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            _builtIn.Clear();
        }
    }
}

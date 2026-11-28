using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;

namespace GameKit.Samples.Minimal
{
    public sealed class MinimalTexts
    {
        // シューターの保存 (Shooter.Language) と別のキーにし、同じプロジェクトに入れても言語の選択を取り合わないようにする。
        public const string DefaultLanguageKey = "GameKit.Minimal.Language";

        public const string LogTag = "[Minimal]";

        public static readonly GameLanguage FallbackLanguage = GameLanguage.English;

        private readonly TextTableLoader _loader;
        private readonly LanguagePreferenceStore _store;

        public MinimalTexts(string languageKey = DefaultLanguageKey)
        {
            _loader = new TextTableLoader(
                MinimalResources.LocalizationFolder,
                MinimalResources.LocalizationFolder,
                MinimalResources.LanguageListFolder,
                FallbackLanguage,
                null,
                LogTag);

            // 前の形式の保存はこのサンプルに無いので、古いキーは読まない。
            _store = new LanguagePreferenceStore(languageKey, null, null, _loader);
            Language = _store.Load();
        }

        public TextTableLoader Loader => _loader;

        public LanguagePreferenceStore Store => _store;

        public GameLanguage Language { get; private set; }

        public StringTable Table => _loader.TableOf(Language);

        public IReadOnlyList<GameLanguage> Available => _loader.AvailableLanguages();

        public string NativeName(GameLanguage language) => GameLanguages.NativeName(language);

        public void Select(GameLanguage language)
        {
            _ = GameLanguages.Code(language);
            Language = language;
            _store.Save(language);
        }

        // 表の無い言語を選ばせないよう、一覧のうち表のある言語だけを回る。
        public GameLanguage SelectNext()
        {
            var available = Available;
            if (available.Count == 0)
            {
                throw new InvalidOperationException("no language has strings under Resources/" + MinimalResources.LocalizationFolder);
            }

            var at = -1;
            for (var i = 0; i < available.Count; i++)
            {
                if (available[i] == Language)
                {
                    at = i;
                    break;
                }
            }

            var next = available[(at + 1) % available.Count];
            Select(next);
            return next;
        }
    }
}

using System;
using GameKit.Core;

namespace Shooter.Runtime
{
    // TextLookup の実体をここで持つのは、どこからでも引ける入り口をアプリ側に置き、core に全体で一つの状態を持たせないため。
    // StringTable でなく ITextSource で受けるのは、ゲームが自分の訳の仕組み (外部の i18n など) へ差し替えられるようにするため。既定は Localizer が今の言語の StringTable を渡す。
    public static class GameText
    {
        private static TextLookup _lookup = new TextLookup(null);

        public static Func<ITextSource> Source => _lookup.Source;

        public static void Use(Func<ITextSource> source)
        {
            _lookup = new TextLookup(source);
        }

        public static string Get(string key)
        {
            return _lookup.Get(key);
        }

        public static string Format(string key, params object[] args)
        {
            return _lookup.Format(key, args);
        }

        public static string Resolve(LocalizedText text)
        {
            return _lookup.Resolve(text);
        }
    }
}

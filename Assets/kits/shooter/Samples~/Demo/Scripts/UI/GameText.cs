using System;
using GameKit.Core;

namespace Shooter.Runtime
{
    // 表を覚えずに引くたびに関数を呼ぶのは、言語が変わった後に組み立てた文字を新しい言語にするため。
    // 引き先が無いときにキーそのものを返すのは、どのキーを引いたかが画面で分かるようにするため。
    // StringTable でなく ITextSource で受けるのは、ゲームが自分の訳の仕組み (外部の i18n など) へ差し替えられるようにするため。既定は Localizer が今の言語の StringTable を渡す。
    public static class GameText
    {
        private static Func<ITextSource> _source;

        public static Func<ITextSource> Source => _source;

        public static void Use(Func<ITextSource> source)
        {
            _source = source;
        }

        public static string Get(string key)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            var source = _source?.Invoke();
            return source == null ? key : source.Get(key);
        }

        public static string Format(string key, params object[] args)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

            var source = _source?.Invoke();
            return source == null ? key : source.Format(key, ResolveNested(source, args));
        }

        public static string Resolve(LocalizedText text)
        {
            var source = _source?.Invoke();
            if (source != null)
            {
                return source.Resolve(text);
            }

            return text.Key;
        }

        // ITextSource.Format は入れ子の文を知らなくてよいので、渡す前にここで解く。呼び出し側の配列を書き換えないよう、入れ子の文があるときだけ写しを作る。
        private static object[] ResolveNested(ITextSource source, object[] args)
        {
            object[] resolved = null;
            for (var i = 0; i < args.Length; i++)
            {
                if (args[i] is LocalizedText nested)
                {
                    resolved ??= (object[])args.Clone();
                    resolved[i] = source.Resolve(nested);
                }
            }

            return resolved ?? args;
        }
    }
}

using System;

namespace GameKit.Core
{
    // 表を覚えずに引くたびに関数を呼ぶのは、言語が変わった後に組み立てた文字を新しい言語にするため。
    // 引き先が無いときにキーそのものを返すのは、どのキーを引いたかが画面で分かるようにするため。
    public sealed class TextLookup
    {
        private readonly Func<ITextSource> _source;

        public TextLookup(Func<ITextSource> source)
        {
            _source = source;
        }

        public Func<ITextSource> Source => _source;

        public string Get(string key)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            var source = _source?.Invoke();
            return source == null ? key : source.Get(key);
        }

        public string Format(string key, params object[] args)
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

        // 引き先が無いときは形を選べないので、形の前のキーを返す。
        public string FormatPlural(string key, PluralOperands count, params object[] args)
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
            return source == null ? key : source.FormatPlural(key, count, ResolveNested(source, args));
        }

        public string Resolve(LocalizedText text)
        {
            var source = _source?.Invoke();
            return source == null ? text.Key : source.Resolve(text);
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

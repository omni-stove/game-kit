using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class LoadingHintSpec
    {
        // どんなヒントを出すかはゲームが決めるので、キットは空の一覧を既定にする。
        public static IReadOnlyList<LoadingHint> DefaultHints { get; } = Array.Empty<LoadingHint>();

        public static LoadingHintSpec Default { get; } = new LoadingHintSpec();

        public LoadingHintSpec(IReadOnlyList<LoadingHint> hints = null)
        {
            // 同じ文のキーを二度書くと、連続を避けても同じ文が続けて出てしまうので、キーで重なりを断る。
            Hints = hints == null ? DefaultHints : SpecLists.UniqueById(hints, h => h.TextKey, nameof(hints));

            var keys = new string[Hints.Count];
            for (var i = 0; i < keys.Length; i++)
            {
                keys[i] = Hints[i].TextKey;
            }

            TextKeys = keys;
        }

        public IReadOnlyList<LoadingHint> Hints { get; }

        // TextKeyCheck に渡して、文字表に無いヒントのキーを見つけられるようにする。
        public IReadOnlyList<string> TextKeys { get; }

        public LoadingHint Find(string textKey)
        {
            return SpecLists.FindById(Hints, h => h.TextKey, textKey);
        }
    }
}

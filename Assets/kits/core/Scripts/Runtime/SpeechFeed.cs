using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 購読者が例外を投げても話した側の処理を止めないよう、ログに出して残りの購読者を呼ぶ。
    // 静的なので、ドメインの再読み込みを切った Play でも前回の購読が残らないよう、Play の開始時に購読をすべて外す。
    public static class SpeechFeed
    {
        public static event Action<SubtitleSpeech> Spoken;

        // 声の素材が無くても流すのは、話した内容は字幕でしか伝わらないことがあるため。
        public static void Say(string speaker, string text)
        {
            if (speaker == null)
            {
                throw new ArgumentNullException(nameof(speaker));
            }

            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            var handlers = Spoken;
            if (handlers == null)
            {
                return;
            }

            var speech = new SubtitleSpeech(speaker, text);
            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<SubtitleSpeech>)handler)(speech);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }

        // 話し手・文・文に入れる語を文言キーで受け、今の言語の文にして流す。話し手のキーが空なら話し手を出さない。
        public static void SayKeys(ITextSource text, string speakerKey, string textKey, IReadOnlyList<string> argKeys)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (speakerKey == null)
            {
                throw new ArgumentNullException(nameof(speakerKey));
            }

            if (textKey == null)
            {
                throw new ArgumentNullException(nameof(textKey));
            }

            var count = argKeys?.Count ?? 0;
            var args = new object[count];
            for (var i = 0; i < count; i++)
            {
                args[i] = Lookup(text, argKeys[i] ?? string.Empty);
            }

            var speaker = speakerKey.Length == 0 ? string.Empty : Lookup(text, speakerKey);

            // 文言が無いキーも、キーのまま字幕に出す。黙ると、話したのかどうかが遊ぶ人に分からないため。
            var line = text.Contains(textKey) ? text.Format(textKey, args) : textKey;
            Say(speaker, line);
        }

        public static void ClearSubscribers()
        {
            Spoken = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            ClearSubscribers();
        }

        private static string Lookup(ITextSource text, string key)
        {
            return text.Contains(key) ? text.Get(key) : key;
        }
    }
}

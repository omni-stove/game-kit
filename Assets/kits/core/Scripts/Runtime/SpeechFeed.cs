using System;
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

        public static void ClearSubscribers()
        {
            Spoken = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            ClearSubscribers();
        }
    }
}

using System;
using UnityEngine;

namespace GameKit.Runtime
{
    // 音が聞こえる人と同じ合図だけを字幕にするため、素材が無くて鳴らなかった音は呼び出す側が流さない。
    // 話した内容は SpeechFeed が受け持つので、ここでは音の合図だけを流す。
    // 購読者が例外を投げても音の処理を止めないよう、ログに出して残りの購読者を呼ぶ。
    // 静的なので、ドメインの再読み込みを切った Play でも前回の購読が残らないよう、Play の開始時に購読をすべて外す。
    public static class SubtitleFeed
    {
        public static event Action<SoundCueSource> CuePlayed;

        public static void Raise(string kindId, Vector3? position, float audibleDistance)
        {
            // 購読者がいなくても Id の誤りを見つけられるよう、先に作って検査する。
            var source = new SoundCueSource(kindId, position, audibleDistance);
            var handlers = CuePlayed;
            if (handlers == null)
            {
                return;
            }

            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<SoundCueSource>)handler)(source);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }

        public static void ClearSubscribers()
        {
            CuePlayed = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            ClearSubscribers();
        }
    }
}

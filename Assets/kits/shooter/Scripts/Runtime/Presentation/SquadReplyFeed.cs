using System;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    // 音の合図は GameKit.Runtime の SubtitleFeed、話した内容は SpeechFeed が受け持つ。分隊の返事は命令の種類 (BotErrandKind) を持ち shooter にしか無いので、ここに残す。
    // 声の素材が無くても知らせるのは、話した内容は音の合図と違い、字幕でしか伝わらないことがあるため。
    // 購読者が例外を投げても命令の処理を止めないよう、ログに出して残りの購読者を呼ぶ。
    // 静的なので、ドメインの再読み込みを切った Play でも前回の購読が残らないよう、Play の開始時に購読をすべて外す。
    public static class SquadReplyFeed
    {
        public static event Action<SquadOrderReply> Replied;

        public static void Reply(SquadOrderReply reply)
        {
            var handlers = Replied;
            if (handlers == null)
            {
                return;
            }

            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<SquadOrderReply>)handler)(reply);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }

        public static void ClearSubscribers()
        {
            Replied = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            ClearSubscribers();
        }
    }

    public readonly struct SquadOrderReply
    {
        private SquadOrderReply(string speaker, BotErrandKind order, bool isTargetDown)
        {
            if (speaker == null)
            {
                throw new ArgumentNullException(nameof(speaker));
            }

            if (!BotErrand.IsOrderKind(order))
            {
                throw new ArgumentOutOfRangeException(nameof(order), order, "order must be a squad order (Hold, Attack or Follow)");
            }

            Speaker = speaker;
            Order = order;
            IsTargetDown = isTargetDown;
        }

        public string Speaker { get; }

        public BotErrandKind Order { get; }

        public bool IsTargetDown { get; }

        public static SquadOrderReply Accepted(string speaker, BotErrandKind order) => new SquadOrderReply(speaker, order, false);

        public static SquadOrderReply TargetDown(string speaker) => new SquadOrderReply(speaker, BotErrandKind.Attack, true);

        public override string ToString() => $"{Speaker} {Order}{(IsTargetDown ? " targetDown" : string.Empty)}";
    }
}

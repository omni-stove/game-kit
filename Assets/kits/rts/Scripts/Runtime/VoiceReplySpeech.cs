using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using Rts.Core;

namespace Rts.Runtime
{
    // ユニットの返事 (文言キー) を、遊ぶ言語の文にして SpeechFeed に流す。字幕と声は SpeechFeed の購読者が出す。
    public static class VoiceReplySpeech
    {
        public static void Say(VoiceReply reply, ITextSource text)
        {
            if (reply == null)
            {
                throw new ArgumentNullException(nameof(reply));
            }

            SpeechFeed.SayKeys(text, reply.SpeakerKey, reply.TextKey, reply.ArgKeys);
        }

        // 溜まった返事をすべて流し、流した数を返す。
        public static int SayAll(VoiceCommander commander, ITextSource text)
        {
            if (commander == null)
            {
                throw new ArgumentNullException(nameof(commander));
            }

            IReadOnlyList<VoiceReply> replies = commander.TakeReplies();
            foreach (var reply in replies)
            {
                Say(reply, text);
            }

            return replies.Count;
        }
    }
}

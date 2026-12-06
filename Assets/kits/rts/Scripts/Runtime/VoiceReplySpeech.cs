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

            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            var args = new object[reply.ArgKeys.Count];
            for (var i = 0; i < args.Length; i++)
            {
                args[i] = Lookup(text, reply.ArgKeys[i]);
            }

            var speaker = reply.SpeakerKey.Length == 0 ? string.Empty : Lookup(text, reply.SpeakerKey);

            // 文言が無いキーも、キーのまま字幕に出す。黙ると、命令が届いたのかどうかが遊ぶ人に分からないため。
            var line = text.Contains(reply.TextKey) ? text.Format(reply.TextKey, args) : reply.TextKey;
            SpeechFeed.Say(speaker, line);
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

        private static string Lookup(ITextSource text, string key)
        {
            return text.Contains(key) ? text.Get(key) : key;
        }
    }
}

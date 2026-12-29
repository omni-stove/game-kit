using System;
using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Runtime
{
    public readonly struct BacklogLine
    {
        public BacklogLine(string speaker, string body)
        {
            RubySpeaker = RubyText.Parse(speaker);
            Speaker = RubySpeaker.Body;
            RubyBody = RubyText.Parse(body);
            Body = RubyBody.Body;
        }

        // ルビの記法を除いた名前。空なら地の文
        public string Speaker { get; }

        public RubyText RubySpeaker { get; }

        // ルビの記法を除いた文
        public string Body { get; }

        public RubyText RubyBody { get; }

        // バックログ (Backlog.Entries) の話者と台詞のキーを text で引いて、同じ順の行にする。
        public static BacklogLine[] Of(IReadOnlyList<BacklogEntry> entries, TextLookup text)
        {
            if (entries == null)
            {
                throw new ArgumentNullException(nameof(entries));
            }

            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            var lines = new BacklogLine[entries.Count];
            for (var i = 0; i < lines.Length; i++)
            {
                var entry = entries[i];
                lines[i] = new BacklogLine(entry.SpeakerKey.Length == 0 ? string.Empty : text.Get(entry.SpeakerKey), text.Get(entry.LineKey));
            }

            return lines;
        }
    }
}

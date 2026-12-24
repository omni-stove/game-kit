using System;
using System.Collections.Generic;

namespace GameKit.DataCheck
{
    // 1 つのフォルダを調べた結果。誤りは数えて終了コードに出し、知らせは数えない。
    public sealed class CheckReport
    {
        private readonly List<string> _errors = new List<string>();
        private readonly List<string> _notes = new List<string>();

        public IReadOnlyList<string> Errors => _errors;

        public IReadOnlyList<string> Notes => _notes;

        public void Error(string message)
        {
            _errors.Add(OneLine(message));
        }

        public void Note(string message)
        {
            _notes.Add(OneLine(message));
        }

        // 1 行に 1 件で出すので、読み手の文に改行があれば空白にする。
        private static string OneLine(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("the message must not be empty", nameof(message));
            }

            return message.Replace("\r\n", " ", StringComparison.Ordinal).Replace('\n', ' ').Replace('\r', ' ').Trim();
        }
    }
}

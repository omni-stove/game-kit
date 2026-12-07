using System;

namespace GameKit.Core
{
    public sealed class ConsentAnswer
    {
        public ConsentAnswer(string documentId, int version, bool granted, long answeredAtUnixSeconds)
        {
            if (string.IsNullOrWhiteSpace(documentId))
            {
                throw new ArgumentException("a consent answer needs the id of its document", nameof(documentId));
            }

            if (version < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(version), version, "version must be at least 1");
            }

            if (answeredAtUnixSeconds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(answeredAtUnixSeconds), answeredAtUnixSeconds, "answeredAtUnixSeconds must not be negative");
            }

            DocumentId = documentId.Trim();
            Version = version;
            Granted = granted;
            AnsweredAtUnixSeconds = answeredAtUnixSeconds;
        }

        public string DocumentId { get; }

        // 答えた版を持つのは、文書の版が上がったときに同意し直しを求めるため。
        public int Version { get; }

        public bool Granted { get; }

        // いつ同意したかを示せるよう、答えた時刻も残す。
        public long AnsweredAtUnixSeconds { get; }
    }
}

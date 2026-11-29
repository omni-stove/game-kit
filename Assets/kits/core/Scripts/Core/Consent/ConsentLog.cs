using System;
using System.Globalization;

namespace GameKit.Core
{
    public static class ConsentLog
    {
        public const string LogTag = "[Consent]";

        public static string Unreadable(string slot, string problem)
        {
            return $"{LogTag} save slot '{slot}' could not be read; asking every document again: {problem}";
        }

        public static string Answered(ConsentDocument document, bool granted)
        {
            Require(document);
            return $"{LogTag} id={document.Id} version={Count(document.Version)} {(granted ? "granted" : "declined")}";
        }

        public static string Revoked(ConsentDocument document)
        {
            Require(document);
            return $"{LogTag} id={document.Id} version={Count(document.Version)} revoked";
        }

        public static string Cleared(string slot)
        {
            return $"{LogTag} cleared every answer in save slot '{slot}'";
        }

        private static string Count(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        private static void Require(ConsentDocument document)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }
        }
    }
}

using System;
using System.Collections.Generic;

namespace Shooter.Core
{
    // キルに付けるタグ。ProgressionSpec の killTags が、タグごとに足す経験値をこの Id で引く。
    public static class KillTags
    {
        public const string Headshot = "headshot";

        public static IReadOnlyList<string> Names { get; } = Array.AsReadOnly(new[] { Headshot });

        private static readonly string[] _none = Array.Empty<string>();

        private static readonly string[] _headshot = { Headshot };

        public static IReadOnlyList<string> Of(KillFeedEntry entry)
        {
            return entry.Headshot ? _headshot : _none;
        }

        public static bool IsKnown(string tag)
        {
            foreach (var name in Names)
            {
                if (Is(tag, name))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool Is(string tag, string expected)
        {
            return string.Equals(tag, expected, StringComparison.Ordinal);
        }
    }
}

using System;
using System.Globalization;

namespace GameKit.Core
{
    // キルに呼び手が付けたタグ (頭への命中など) ごとに、キルの経験値へ足す分。
    public sealed class ProgressionKillTag
    {
        public ProgressionKillTag(string tag, int xp)
        {
            Tag = SpecLists.Id(tag, nameof(tag));
            Xp = SpecGuard.NonNegative(xp, nameof(xp));
        }

        public string Tag { get; }

        public int Xp { get; }

        public bool Is(string tag)
        {
            return string.Equals(Tag, tag, StringComparison.Ordinal);
        }

        public override string ToString()
        {
            return Tag + "+" + Xp.ToString(CultureInfo.InvariantCulture);
        }
    }
}

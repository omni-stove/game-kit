using System;
using System.Globalization;

namespace GameKit.Core
{
    public readonly struct CodexProgress : IEquatable<CodexProgress>
    {
        public CodexProgress(string category, int total, int discovered, int completed)
        {
            if (string.IsNullOrWhiteSpace(category))
            {
                throw new ArgumentException("category must not be empty", nameof(category));
            }

            if (total < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(total), total, "total must not be negative");
            }

            if (discovered < 0 || discovered > total)
            {
                throw new ArgumentOutOfRangeException(nameof(discovered), discovered, "discovered must be between 0 and total");
            }

            if (completed < 0 || completed > discovered)
            {
                throw new ArgumentOutOfRangeException(nameof(completed), completed, "completed must be between 0 and discovered");
            }

            Category = category.Trim();
            Total = total;
            Discovered = discovered;
            Completed = completed;
        }

        public string Category { get; }

        public int Total { get; }

        public int Discovered { get; }

        public int Completed { get; }

        // 項目の無い分類を 0 にするのは、空の分類を埋まった扱いにして全体の達成の表示を先に出さないため。
        public float Fraction => Total == 0 ? 0f : (float)Completed / Total;

        public bool Equals(CodexProgress other)
        {
            return string.Equals(Category, other.Category, StringComparison.Ordinal)
                && Total == other.Total
                && Discovered == other.Discovered
                && Completed == other.Completed;
        }

        public override bool Equals(object obj)
        {
            return obj is CodexProgress other && Equals(other);
        }

        public static bool operator ==(CodexProgress left, CodexProgress right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(CodexProgress left, CodexProgress right)
        {
            return !left.Equals(right);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Category == null ? 0 : StringComparer.Ordinal.GetHashCode(Category), Total, Discovered, Completed);
        }

        public override string ToString()
        {
            return string.Format(
                CultureInfo.InvariantCulture, "{0} {1}/{2} discovered={3}", Category, Completed, Total, Discovered);
        }
    }
}

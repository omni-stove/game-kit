using System;

namespace GameKit.Core
{
    public sealed class BackupSaveSpec
    {
        public const int DefaultGenerations = 3;

        public const int MinGenerations = 1;

        // 書くたびに全世代を 1 つずつ写すので、大きすぎる値で 1 回のセーブが重くならないよう上限を置く。
        public const int MaxGenerations = 16;

        public static BackupSaveSpec Default { get; } = new BackupSaveSpec();

        public BackupSaveSpec(int generations = DefaultGenerations)
        {
            if (generations < MinGenerations || generations > MaxGenerations)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(generations), generations, $"generations must be between {MinGenerations} and {MaxGenerations}");
            }

            Generations = generations;
        }

        public int Generations { get; }
    }
}

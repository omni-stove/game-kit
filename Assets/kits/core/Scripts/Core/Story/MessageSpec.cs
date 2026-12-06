using System;

namespace GameKit.Core
{
    public sealed class MessageSpec
    {
        public const int DefaultBacklogCapacity = 100;
        public const float DefaultAutoWaitSeconds = 1.5f;
        public const float DefaultSkipIntervalSeconds = 0.05f;

        public static MessageSpec Default { get; } = new MessageSpec();

        public MessageSpec(
            TypewriterSpec typewriter = null,
            int backlogCapacity = DefaultBacklogCapacity,
            float autoWaitSeconds = DefaultAutoWaitSeconds,
            float skipIntervalSeconds = DefaultSkipIntervalSeconds)
        {
            Typewriter = typewriter ?? TypewriterSpec.Default;
            BacklogCapacity = SpecGuard.AtLeast(backlogCapacity, 1, nameof(backlogCapacity));
            AutoWaitSeconds = SpecGuard.NonNegativeFinite(autoWaitSeconds, nameof(autoWaitSeconds));
            SkipIntervalSeconds = SpecGuard.NonNegativeFinite(skipIntervalSeconds, nameof(skipIntervalSeconds));
        }

        public TypewriterSpec Typewriter { get; }

        public int BacklogCapacity { get; }

        // オートで、全文を見せ終えてから次へ送るまでの秒
        public float AutoWaitSeconds { get; }

        // スキップで、1 つの台詞を見せてから次へ送るまでの秒。0 でも 1 回の Tick で送るのは 1 つだけにする。
        public float SkipIntervalSeconds { get; }

        public MessageSpec WithTypewriter(TypewriterSpec typewriter)
        {
            return new MessageSpec(typewriter ?? throw new ArgumentNullException(nameof(typewriter)), BacklogCapacity, AutoWaitSeconds, SkipIntervalSeconds);
        }
    }
}

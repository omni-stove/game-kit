using System;

namespace GameKit.Core
{
    public sealed class StatModifier
    {
        public const float Permanent = float.PositiveInfinity;

        public StatModifier(string statId, string sourceId, StatModifierKind kind, float value, float durationSeconds = Permanent)
        {
            StatId = SpecLists.Id(statId, nameof(statId));
            SourceId = SpecLists.Id(sourceId, nameof(sourceId));
            Kind = SpecGuard.Defined(kind, nameof(kind));
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, nameof(value) + " must be finite");
            }

            // 外れない補正は Permanent (無限大) で表すので、無限大だけは通す。
            if (!(durationSeconds > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(durationSeconds), durationSeconds, nameof(durationSeconds) + " must be positive");
            }

            Value = value;
            DurationSeconds = durationSeconds;
        }

        public string StatId { get; }

        public string SourceId { get; }

        public StatModifierKind Kind { get; }

        public float Value { get; }

        public float DurationSeconds { get; }

        public bool Expires => !float.IsPositiveInfinity(DurationSeconds);
    }
}

using GameKit.Core;

namespace Shooter.Core
{
    public sealed class AreaEffectSpec
    {
        public const float DefaultBurnSeconds = 3f;

        public AreaEffectSpec(
            float radius,
            float durationSeconds,
            float tickSeconds,
            int damagePerTick,
            StatusEffectSpec statusEffect = null,
            string visualId = null,
            float burnSeconds = DefaultBurnSeconds)
        {
            Radius = SpecGuard.PositiveFinite(radius, nameof(radius));
            DurationSeconds = SpecGuard.PositiveFinite(durationSeconds, nameof(durationSeconds));
            TickSeconds = SpecGuard.PositiveFinite(tickSeconds, nameof(tickSeconds));
            DamagePerTick = SpecGuard.NonNegative(damagePerTick, nameof(damagePerTick));
            StatusEffect = statusEffect;
            VisualId = SpecGuard.ReferenceId(visualId);
            BurnSeconds = SpecGuard.PositiveFinite(burnSeconds, nameof(burnSeconds));
        }

        public float Radius { get; }

        public float DurationSeconds { get; }

        public float TickSeconds { get; }

        public int DamagePerTick { get; }

        public StatusEffectSpec StatusEffect { get; }

        public string VisualId { get; }

        public float BurnSeconds { get; }
    }
}

using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class HitStopSpec
    {
        public const string DefaultReason = "hitStop";

        public const string LightId = "light";
        public const string MediumId = "medium";
        public const string HeavyId = "heavy";

        public const float DefaultLightSeconds = 0.04f;
        public const float DefaultLightScale = 0.1f;
        public const float DefaultMediumSeconds = 0.07f;
        public const float DefaultMediumScale = 0.05f;
        public const float DefaultHeavySeconds = 0.12f;
        public const float DefaultHeavyScale = 0.02f;

        public static IReadOnlyList<HitStopStrength> DefaultStrengths { get; } = new[]
        {
            new HitStopStrength(LightId, DefaultLightSeconds, DefaultLightScale),
            new HitStopStrength(MediumId, DefaultMediumSeconds, DefaultMediumScale),
            new HitStopStrength(HeavyId, DefaultHeavySeconds, DefaultHeavyScale),
        };

        public static HitStopSpec Default { get; } = new HitStopSpec();

        public HitStopSpec(string reason = DefaultReason, IReadOnlyList<HitStopStrength> strengths = null)
        {
            // TimeScaleArbitration は理由ごとに 1 つの要求を持つので、ほかの減速と取り違えないよう空の理由は断る。
            Reason = SpecLists.Id(reason, nameof(reason));
            Strengths = SpecLists.UniqueById(strengths ?? DefaultStrengths, s => s.Id, nameof(strengths));
        }

        public string Reason { get; }

        public IReadOnlyList<HitStopStrength> Strengths { get; }

        public HitStopStrength Find(string id)
        {
            return SpecLists.FindById(Strengths, s => s.Id, id);
        }
    }
}

namespace GameKit.Core
{
    public sealed class EaseSpec
    {
        public const float DefaultBackOvershoot = 1.70158f;
        public const float DefaultElasticPeriod = 0.3f;

        public static EaseSpec Default { get; } = new EaseSpec();

        public EaseSpec(float backOvershoot = DefaultBackOvershoot, float elasticPeriod = DefaultElasticPeriod)
        {
            // 0 は行き過ぎない形として使えるので断らない。
            BackOvershoot = SpecGuard.NonNegativeFinite(backOvershoot, nameof(backOvershoot));
            ElasticPeriod = SpecGuard.PositiveFinite(elasticPeriod, nameof(elasticPeriod));
        }

        public float BackOvershoot { get; }

        public float ElasticPeriod { get; }
    }
}

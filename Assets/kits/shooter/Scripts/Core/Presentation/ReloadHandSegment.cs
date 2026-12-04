namespace Shooter.Core
{
    public readonly struct ReloadHandSegment
    {
        public static readonly ReloadHandSegment Rest = new ReloadHandSegment(ReloadHandPoint.Support, ReloadHandPoint.Support, 0f);

        public ReloadHandSegment(ReloadHandPoint from, ReloadHandPoint to, float blend)
        {
            From = from;
            To = to;
            Blend = blend;
        }

        public ReloadHandPoint From { get; }

        public ReloadHandPoint To { get; }

        public float Blend { get; }

        public ReloadHandWeights Weights => ReloadHandWeights.Between(From, To, Blend);
    }
}

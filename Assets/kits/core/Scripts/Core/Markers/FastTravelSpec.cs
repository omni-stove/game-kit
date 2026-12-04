using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class FastTravelSpec
    {
        public const float DefaultDiscoverRadius = 5f;

        public static FastTravelSpec Default { get; } = new FastTravelSpec();

        public FastTravelSpec(IReadOnlyList<FastTravelPoint> points = null, float discoverRadius = DefaultDiscoverRadius)
        {
            Points = SpecLists.UniqueById(points ?? Array.Empty<FastTravelPoint>(), point => point.Id, nameof(points));
            DiscoverRadius = SpecGuard.NonNegativeFinite(discoverRadius, nameof(discoverRadius));
        }

        public IReadOnlyList<FastTravelPoint> Points { get; }

        public float DiscoverRadius { get; }

        public FastTravelPoint Find(string id)
        {
            return SpecLists.FindById(Points, point => point.Id, id);
        }
    }
}

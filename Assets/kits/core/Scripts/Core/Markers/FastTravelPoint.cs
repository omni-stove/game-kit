using System.Numerics;

namespace GameKit.Core
{
    public sealed class FastTravelPoint
    {
        public FastTravelPoint(string id, Vector3 position, float headingDegrees = 0f, string nameKey = null, bool discoveredAtStart = false)
        {
            Id = SpecLists.Id(id, nameof(id));
            Position = MinimapContact.RequireFinite(position, nameof(position));
            HeadingDegrees = MinimapContact.NormalizeHeading(headingDegrees, nameof(headingDegrees));
            NameKey = SpecGuard.NameKey(nameKey);
            DiscoveredAtStart = discoveredAtStart;
        }

        public string Id { get; }

        public Vector3 Position { get; }

        public float HeadingDegrees { get; }

        public string NameKey { get; }

        public bool DiscoveredAtStart { get; }

        public override string ToString()
        {
            return Id + " " + MinimapContact.DescribePose(Position, HeadingDegrees);
        }
    }
}

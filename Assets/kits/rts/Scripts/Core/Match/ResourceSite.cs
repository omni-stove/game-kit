using GameKit.Navigation;

namespace Rts.Core
{
    public sealed class ResourceSite
    {
        internal ResourceSite(int id, SiteSpec spec)
        {
            Id = id;
            ResourceId = spec.ResourceId;
            Cell = spec.Cell;
            Remaining = spec.Amount;
        }

        public int Id { get; }

        public string ResourceId { get; }

        public Cell Cell { get; }

        public int Remaining { get; internal set; }

        public bool Depleted => Remaining <= 0;
    }
}

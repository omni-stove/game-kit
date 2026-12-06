namespace Brawler.Core
{
    public sealed class Pickup
    {
        internal Pickup(ItemSpec item, float x, float z)
        {
            Item = item;
            X = x;
            Z = z;
        }

        public ItemSpec Item { get; }

        public float X { get; }

        public float Z { get; }

        public bool Taken { get; internal set; }
    }
}

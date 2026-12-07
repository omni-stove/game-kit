using System.Numerics;
using GameKit.Navigation;

namespace Rts.Core
{
    public sealed class Building
    {
        internal Building(int id, BuildingSpec spec, string factionId, Cell cell)
        {
            Id = id;
            Spec = spec;
            FactionId = factionId;
            Cell = cell;
            Health = spec.MaxHealth;
        }

        public int Id { get; }

        public BuildingSpec Spec { get; }

        public string TypeId => Spec.Id;

        public string FactionId { get; }

        // 占めるマスの左上。
        public Cell Cell { get; }

        public Vector2 Center => new Vector2(Cell.X + (Spec.Width * 0.5f), Cell.Y + (Spec.Height * 0.5f));

        public int Health { get; internal set; }

        public bool Alive => Health > 0;

        public bool Covers(Cell cell)
        {
            return Spec.Covers(Cell, cell);
        }
    }
}

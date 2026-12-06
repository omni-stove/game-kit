using System.Numerics;

namespace Rts.Core
{
    // 狙う相手か撃つ側の、ユニットか建物のどちらか。
    internal readonly struct Body
    {
        private Body(Unit unit, Building building)
        {
            Unit = unit;
            Building = building;
        }

        public Unit Unit { get; }

        public Building Building { get; }

        public bool Exists => Unit != null || Building != null;

        public int Id => Unit != null ? Unit.Id : Building?.Id ?? 0;

        public string FactionId => Unit != null ? Unit.FactionId : Building?.FactionId;

        public bool Alive => Unit != null ? Unit.Alive : Building != null && Building.Alive;

        public int Health => Unit != null ? Unit.Health : Building?.Health ?? 0;

        public Vector2 Center => Unit != null ? Unit.Position : Building?.Center ?? Vector2.Zero;

        public static Body Of(Unit unit)
        {
            return new Body(unit, null);
        }

        public static Body Of(Building building)
        {
            return new Body(null, building);
        }
    }
}

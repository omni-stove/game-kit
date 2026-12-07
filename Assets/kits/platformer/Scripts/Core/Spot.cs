using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace Platformer.Core
{
    // 部屋の中のマス。行は下から数える。置いたものはこのマスの下の辺の真ん中に足を着ける。
    public readonly struct Spot
    {
        public Spot(int column, int row)
        {
            Column = SpecGuard.NonNegative(column, nameof(column));
            Row = SpecGuard.NonNegative(row, nameof(row));
        }

        public int Column { get; }

        public int Row { get; }

        public Vector2 Feet(float tileSize)
        {
            return new Vector2((Column + 0.5f) * tileSize, Row * tileSize);
        }

        public Aabb2 Cell(float tileSize)
        {
            return new Aabb2(Column * tileSize, Row * tileSize, tileSize, tileSize);
        }

        public override string ToString()
        {
            return "[" + Column + ", " + Row + "]";
        }
    }
}

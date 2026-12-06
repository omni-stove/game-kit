using System;

namespace Rpg.Core
{
    // マップの行は上から並べて書くので、y は下へ向かって増える。
    public static class FieldDirections
    {
        public static int Dx(FieldDirection direction)
        {
            switch (direction)
            {
                case FieldDirection.Left:
                    return -1;
                case FieldDirection.Right:
                    return 1;
                case FieldDirection.Down:
                case FieldDirection.Up:
                    return 0;
                default:
                    throw new ArgumentOutOfRangeException(nameof(direction), direction, "unknown field direction");
            }
        }

        public static int Dy(FieldDirection direction)
        {
            switch (direction)
            {
                case FieldDirection.Down:
                    return 1;
                case FieldDirection.Up:
                    return -1;
                case FieldDirection.Left:
                case FieldDirection.Right:
                    return 0;
                default:
                    throw new ArgumentOutOfRangeException(nameof(direction), direction, "unknown field direction");
            }
        }

        public static FieldDirection Opposite(FieldDirection direction)
        {
            switch (direction)
            {
                case FieldDirection.Down:
                    return FieldDirection.Up;
                case FieldDirection.Up:
                    return FieldDirection.Down;
                case FieldDirection.Left:
                    return FieldDirection.Right;
                case FieldDirection.Right:
                    return FieldDirection.Left;
                default:
                    throw new ArgumentOutOfRangeException(nameof(direction), direction, "unknown field direction");
            }
        }
    }
}

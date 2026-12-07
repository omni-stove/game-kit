using System;

namespace GameKit.Core
{
    // From の Yaw (度) から先で、パーツのアトラスの Cell 番目のコマを出す。
    public sealed class FacePartCell
    {
        public FacePartCell(float from, int cell)
        {
            if (!(from >= -FaceViewAngles.MaxYaw && from <= FaceViewAngles.MaxYaw))
            {
                throw new ArgumentOutOfRangeException(nameof(from), from, nameof(from) + " must be between -180 and 180");
            }

            From = from;
            Cell = SpecGuard.NonNegative(cell, nameof(cell));
        }

        public float From { get; }

        public int Cell { get; }
    }
}

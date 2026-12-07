using System;
using System.Numerics;

namespace GameKit.World
{
    // 回らない箱の当たり。ステージの壁と床も、動く足場も、体もこれで持つ。
    public readonly struct Aabb3
    {
        public Aabb3(Vector3 min, Vector3 max)
        {
            if (!WorldGeometry.IsFinite(min))
            {
                throw new ArgumentOutOfRangeException(nameof(min), min, "min must be finite");
            }

            if (!WorldGeometry.IsFinite(max))
            {
                throw new ArgumentOutOfRangeException(nameof(max), max, "max must be finite");
            }

            // 厚みの無い箱は当たりを持たず、見た目だけの壁になってしまう。
            if (!(max.X > min.X && max.Y > min.Y && max.Z > min.Z))
            {
                throw new ArgumentOutOfRangeException(nameof(max), max, "max must be greater than min on every axis");
            }

            Min = min;
            Max = max;
        }

        public Vector3 Min { get; }

        public Vector3 Max { get; }

        public Vector3 Size => Max - Min;

        public Vector3 HalfExtents => (Max - Min) / 2f;

        public Vector3 Center => (Min + Max) / 2f;

        public Vector3 Feet => new Vector3((Min.X + Max.X) / 2f, Min.Y, (Min.Z + Max.Z) / 2f);

        public static Aabb3 FromCenter(Vector3 center, Vector3 size)
        {
            var half = size / 2f;
            return new Aabb3(center - half, center + half);
        }

        public static Aabb3 FromFeet(Vector3 feet, float radius, float height)
        {
            return new Aabb3(new Vector3(feet.X - radius, feet.Y, feet.Z - radius), new Vector3(feet.X + radius, feet.Y + height, feet.Z + radius));
        }

        public Aabb3 Moved(Vector3 delta)
        {
            return new Aabb3(Min + delta, Max + delta);
        }

        // WorldGeometry.AabbOverlap と違い、面が接しているだけでは重ならないとする。足場の隣に立っているだけでチェックポイントに触れたことにしないため。
        public bool Overlaps(Aabb3 other)
        {
            return Min.X < other.Max.X && other.Min.X < Max.X
                && Min.Y < other.Max.Y && other.Min.Y < Max.Y
                && Min.Z < other.Max.Z && other.Min.Z < Max.Z;
        }
    }
}

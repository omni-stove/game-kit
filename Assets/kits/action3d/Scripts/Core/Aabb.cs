using System;
using System.Numerics;

namespace Action3D.Core
{
    // 回らない箱の当たり。ステージの壁と床も、動く足場も、自機の体もこれで持つ。
    public readonly struct Aabb
    {
        public Aabb(Vector3 min, Vector3 max)
        {
            if (!IsFinite(min))
            {
                throw new ArgumentOutOfRangeException(nameof(min), min, "min must be finite");
            }

            if (!IsFinite(max))
            {
                throw new ArgumentOutOfRangeException(nameof(max), max, "max must be finite");
            }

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

        public Vector3 Center => (Min + Max) / 2f;

        // 足元の中心は、体の箱の底の面の真ん中。
        public Vector3 Feet => new Vector3((Min.X + Max.X) / 2f, Min.Y, (Min.Z + Max.Z) / 2f);

        public static Aabb FromCenter(Vector3 center, Vector3 size)
        {
            var half = size / 2f;
            return new Aabb(center - half, center + half);
        }

        public static Aabb FromFeet(Vector3 feet, float radius, float height)
        {
            return new Aabb(new Vector3(feet.X - radius, feet.Y, feet.Z - radius), new Vector3(feet.X + radius, feet.Y + height, feet.Z + radius));
        }

        public Aabb Moved(Vector3 delta)
        {
            return new Aabb(Min + delta, Max + delta);
        }

        // 面が接しているだけでは重ならないとする。足場の隣に立っているだけでチェックポイントに触れたことにしないため。
        public bool Overlaps(Aabb other)
        {
            return Min.X < other.Max.X && other.Min.X < Max.X
                && Min.Y < other.Max.Y && other.Min.Y < Max.Y
                && Min.Z < other.Max.Z && other.Min.Z < Max.Z;
        }

        internal static bool IsFinite(Vector3 v)
        {
            return !(float.IsNaN(v.X) || float.IsInfinity(v.X) || float.IsNaN(v.Y) || float.IsInfinity(v.Y) || float.IsNaN(v.Z) || float.IsInfinity(v.Z));
        }
    }
}

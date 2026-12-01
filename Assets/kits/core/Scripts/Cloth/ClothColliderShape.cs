using System.Runtime.InteropServices;
using Unity.Mathematics;

namespace GameKit.Cloth
{
    public enum ClothColliderKind
    {
        Sphere,
        Capsule,
    }

    // Burst のジョブと GPU のバッファにそのまま渡すので、参照型を持たず並びを固定する。球は Start と End が同じ点になる。
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct ClothColliderShape
    {
        public readonly float3 Start;
        public readonly float Radius;
        public readonly float3 End;
        public readonly ClothColliderKind Kind;

        public ClothColliderShape(ClothColliderKind kind, float3 start, float3 end, float radius)
        {
            Kind = kind;
            Start = start;
            End = end;
            Radius = radius;
        }

        public static ClothColliderShape Sphere(float3 center, float radius)
        {
            return new ClothColliderShape(ClothColliderKind.Sphere, center, center, radius);
        }

        public static ClothColliderShape Capsule(float3 start, float3 end, float radius)
        {
            return new ClothColliderShape(ClothColliderKind.Capsule, start, end, radius);
        }

        public float3 ClosestPointOnAxis(float3 point)
        {
            var axis = End - Start;
            var lengthSq = math.lengthsq(axis);
            if (lengthSq <= 0f)
            {
                return Start;
            }

            var t = math.saturate(math.dot(point - Start, axis) / lengthSq);
            return Start + axis * t;
        }
    }
}

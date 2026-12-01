using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Mathematics;

namespace GameKit.Cloth
{
    internal static class ClothSelfContactKind
    {
        public const int SelfVertexTriangle = 0;
        public const int SelfEdgeEdge = 1;
        public const int OtherVertexTriangle = 2;
        public const int OtherEdgeEdge = 3;
    }

    // GPU のバッファにそのまま積むので、並びを ClothSelfCollision.compute の Contact と同じ宣言の順に固定する。
    // 粒子と三角形は A が粒子、B・C・D が三角形。辺と辺は A・B が自分の辺、C・D が相手の辺。Other の付く種類は B〜D がほかの布の粒子を指す。
    [StructLayout(LayoutKind.Sequential)]
    internal struct ClothSelfContact
    {
        public int Kind;
        public int A;
        public int B;
        public int C;
        public int D;

        // サブステップの始めに自分がいた側を指す向き。突き抜けた後も、この側へ戻す。
        public float3 Normal;
    }

    // ClothSelfCollision.compute と同じ式を同じ順で書く。式を変えるときは両方を変える。
    internal static class ClothSelfCollisionMath
    {
        public const float LengthEpsilon = 1e-6f;
        public const float DegenerateEpsilon = 1e-12f;
        public const float ParallelEpsilon = 1e-6f;

        // 接触の押し出しを整数で足し合わせる。GPU の InterlockedAdd は足す順が毎回変わるので、浮動小数で足すと結果が実行ごとに揺れる。
        public const float CorrectionScale = 16777216f;

        // 1 粒子に 100 を超える接触が重なっても int の範囲を超えないよう、1 つの押し出しをこの長さ (m) までに抑える。
        public const float MaxCorrection = 1f;

        // 焼いた位置はメッシュのローカル空間なので、ワールドの厚みをローカルの長さに直して比べる。拡大率は体積から見た一様な値で近似する。
        public static float LocalThickness(float thickness, float4x4 localToWorld)
        {
            var scale = math.pow(math.abs(math.determinant(localToWorld)), 1f / 3f);
            return scale > 0f ? thickness / scale : thickness;
        }

        public static float3 ClosestOnTriangle(float3 p, float3 a, float3 b, float3 c)
        {
            var ab = b - a;
            var ac = c - a;
            var ap = p - a;
            var d1 = math.dot(ab, ap);
            var d2 = math.dot(ac, ap);
            if (d1 <= 0f && d2 <= 0f)
            {
                return new float3(1f, 0f, 0f);
            }

            var bp = p - b;
            var d3 = math.dot(ab, bp);
            var d4 = math.dot(ac, bp);
            if (d3 >= 0f && d4 <= d3)
            {
                return new float3(0f, 1f, 0f);
            }

            var vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f)
            {
                var v = d1 / (d1 - d3);
                return new float3(1f - v, v, 0f);
            }

            var cp = p - c;
            var d5 = math.dot(ab, cp);
            var d6 = math.dot(ac, cp);
            if (d6 >= 0f && d5 <= d6)
            {
                return new float3(0f, 0f, 1f);
            }

            var vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f)
            {
                var w = d2 / (d2 - d6);
                return new float3(1f - w, 0f, w);
            }

            var va = d3 * d6 - d5 * d4;
            if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f)
            {
                var w = (d4 - d3) / ((d4 - d3) + (d5 - d6));
                return new float3(0f, 1f - w, w);
            }

            var sum = va + vb + vc;
            var vv = vb / sum;
            var ww = vc / sum;
            return new float3(1f - vv - ww, vv, ww);
        }

        public static float2 ClosestOnSegments(float3 p1, float3 p2, float3 q1, float3 q2)
        {
            var d1 = p2 - p1;
            var d2 = q2 - q1;
            var r = p1 - q1;
            var a = math.dot(d1, d1);
            var e = math.dot(d2, d2);
            var f = math.dot(d2, r);
            if (a <= DegenerateEpsilon && e <= DegenerateEpsilon)
            {
                return float2.zero;
            }

            if (a <= DegenerateEpsilon)
            {
                return new float2(0f, math.saturate(f / e));
            }

            var c = math.dot(d1, r);
            if (e <= DegenerateEpsilon)
            {
                return new float2(math.saturate(-c / a), 0f);
            }

            var b = math.dot(d1, d2);
            var denominator = a * e - b * b;
            var s = denominator > ParallelEpsilon * a * e ? math.saturate((b * f - c * e) / denominator) : 0f;
            var t = (b * s + f) / e;
            if (t < 0f)
            {
                return new float2(math.saturate(-c / a), 0f);
            }

            if (t > 1f)
            {
                return new float2(math.saturate((b - c) / a), 1f);
            }

            return new float2(s, t);
        }

        public static bool TryTriangleNormal(float3 a, float3 b, float3 c, out float3 normal)
        {
            var n = math.cross(b - a, c - a);
            var lengthSq = math.dot(n, n);
            if (lengthSq <= DegenerateEpsilon)
            {
                normal = float3.zero;
                return false;
            }

            normal = n / math.sqrt(lengthSq);
            return true;
        }

        public static bool TryVertexTriangleSide(float3 p, float3 a, float3 b, float3 c, out float3 side)
        {
            if (!TryTriangleNormal(a, b, c, out var normal))
            {
                side = float3.zero;
                return false;
            }

            side = math.dot(p - a, normal) < 0f ? -normal : normal;
            return true;
        }

        public static bool TryEdgeEdgeSide(float3 p1, float3 p2, float3 q1, float3 q2, out float3 side)
        {
            var st = ClosestOnSegments(p1, p2, q1, q2);
            var d = math.lerp(p1, p2, st.x) - math.lerp(q1, q2, st.y);
            var lengthSq = math.dot(d, d);
            if (lengthSq > LengthEpsilon * LengthEpsilon)
            {
                side = d / math.sqrt(lengthSq);
                return true;
            }

            // 始めから辺どうしが交わっているときは、2 本の辺に垂直な向きを側の代わりにする。
            var n = math.cross(p2 - p1, q2 - q1);
            var nSq = math.dot(n, n);
            if (nSq <= DegenerateEpsilon)
            {
                side = float3.zero;
                return false;
            }

            side = n / math.sqrt(nSq);
            return true;
        }

        public static float VertexTriangleDistance(float3 p, float3 a, float3 b, float3 c)
        {
            var bary = ClosestOnTriangle(p, a, b, c);
            return math.length(p - (bary.x * a + bary.y * b + bary.z * c));
        }

        public static float EdgeEdgeDistance(float3 p1, float3 p2, float3 q1, float3 q2)
        {
            var st = ClosestOnSegments(p1, p2, q1, q2);
            return math.length(math.lerp(p1, p2, st.x) - math.lerp(q1, q2, st.y));
        }

        public static void SolveVertexTriangle(
            float3 p,
            float3 a,
            float3 b,
            float3 c,
            float wp,
            float wa,
            float wb,
            float wc,
            float3 side,
            float thickness,
            out float3 dp,
            out float3 da,
            out float3 db,
            out float3 dc)
        {
            dp = float3.zero;
            da = float3.zero;
            db = float3.zero;
            dc = float3.zero;
            if (!TryTriangleNormal(a, b, c, out var normal))
            {
                return;
            }

            if (math.dot(normal, side) < 0f)
            {
                normal = -normal;
            }

            var bary = ClosestOnTriangle(p, a, b, c);
            var d = p - (bary.x * a + bary.y * b + bary.z * c);
            float3 direction;
            float error;
            if (bary.x > 0f && bary.y > 0f && bary.z > 0f)
            {
                direction = normal;
                error = math.dot(d, normal) - thickness;
            }
            else
            {
                // 面の外の縁で突き抜けたものは辺と辺の接触が戻すので、ここでは始めと同じ側にいるものだけを離す。
                var distanceSq = math.dot(d, d);
                if (distanceSq <= LengthEpsilon * LengthEpsilon || math.dot(d, side) < 0f)
                {
                    return;
                }

                var distance = math.sqrt(distanceSq);
                direction = d / distance;
                error = distance - thickness;
            }

            if (error >= 0f)
            {
                return;
            }

            var denominator = wp + bary.x * bary.x * wa + bary.y * bary.y * wb + bary.z * bary.z * wc;
            if (denominator <= 0f)
            {
                return;
            }

            var lambda = -error / denominator;
            dp = wp * lambda * direction;
            da = -wa * bary.x * lambda * direction;
            db = -wb * bary.y * lambda * direction;
            dc = -wc * bary.z * lambda * direction;
        }

        public static void SolveEdgeEdge(
            float3 p1,
            float3 p2,
            float3 q1,
            float3 q2,
            float w1,
            float w2,
            float w3,
            float w4,
            float3 side,
            float thickness,
            out float3 d1,
            out float3 d2,
            out float3 d3,
            out float3 d4)
        {
            d1 = float3.zero;
            d2 = float3.zero;
            d3 = float3.zero;
            d4 = float3.zero;
            var st = ClosestOnSegments(p1, p2, q1, q2);
            var s = st.x;
            var t = st.y;

            // 端で最も近いときは粒子と三角形の接触と同じ所を押すので、二重に押さないよう辺の内側どうしだけを扱う。
            if (s <= 0f || s >= 1f || t <= 0f || t >= 1f)
            {
                return;
            }

            var d = math.lerp(p1, p2, s) - math.lerp(q1, q2, t);
            var distanceSq = math.dot(d, d);
            float3 direction;
            float error;
            if (distanceSq > LengthEpsilon * LengthEpsilon && math.dot(d, side) > 0f)
            {
                var distance = math.sqrt(distanceSq);
                direction = d / distance;
                error = distance - thickness;
            }
            else
            {
                direction = side;
                error = math.dot(d, side) - thickness;
            }

            if (error >= 0f)
            {
                return;
            }

            var denominator = (1f - s) * (1f - s) * w1 + s * s * w2 + (1f - t) * (1f - t) * w3 + t * t * w4;
            if (denominator <= 0f)
            {
                return;
            }

            var lambda = -error / denominator;
            d1 = w1 * (1f - s) * lambda * direction;
            d2 = w2 * s * lambda * direction;
            d3 = -w3 * (1f - t) * lambda * direction;
            d4 = -w4 * t * lambda * direction;
        }

        public static int3 Quantize(float3 correction)
        {
            return (int3)math.round(math.clamp(correction, -MaxCorrection, MaxCorrection) * CorrectionScale);
        }

        public static void Add(NativeArray<int4> sums, int particle, float3 correction)
        {
            if (math.all(correction == float3.zero))
            {
                return;
            }

            sums[particle] += new int4(Quantize(correction), 1);
        }

        public static float3 Averaged(int4 sum)
        {
            return (float3)sum.xyz / (CorrectionScale * sum.w);
        }
    }
}

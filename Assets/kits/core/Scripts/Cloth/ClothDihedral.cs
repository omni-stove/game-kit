using Unity.Mathematics;

namespace GameKit.Cloth
{
    // 曲げ拘束の静止角 (Cooker) と解く側 (Solver) が同じ向きの角を使うよう、ここだけで角とその勾配を出す。
    // a と b が 2 つの三角形の共有する辺、c と d がそれぞれの三角形の残りの頂点。平らなら 0。
    public static class ClothDihedral
    {
        private const float DegenerateEpsilon = 1e-12f;

        public static float Angle(float3 a, float3 b, float3 c, float3 d)
        {
            return TryGradients(a, b, c, d, out var angle, out _, out _, out _, out _) ? angle : 0f;
        }

        // 勾配は Bridson ら (2003) の式。縮んだ三角形では向きが決まらないので false を返し、呼ぶ側はその拘束を飛ばす。
        public static bool TryGradients(
            float3 a,
            float3 b,
            float3 c,
            float3 d,
            out float angle,
            out float3 gradientA,
            out float3 gradientB,
            out float3 gradientC,
            out float3 gradientD)
        {
            angle = 0f;
            gradientA = float3.zero;
            gradientB = float3.zero;
            gradientC = float3.zero;
            gradientD = float3.zero;

            var edge = b - a;
            var edgeLengthSq = math.lengthsq(edge);
            var n1 = math.cross(c - a, c - b);
            var n2 = math.cross(d - b, d - a);
            var n1Sq = math.lengthsq(n1);
            var n2Sq = math.lengthsq(n2);
            if (edgeLengthSq <= DegenerateEpsilon || n1Sq <= DegenerateEpsilon || n2Sq <= DegenerateEpsilon)
            {
                return false;
            }

            var edgeLength = math.sqrt(edgeLengthSq);
            var edgeDir = edge / edgeLength;
            var n1Hat = n1 * math.rsqrt(n1Sq);
            var n2Hat = n2 * math.rsqrt(n2Sq);
            angle = math.atan2(math.dot(math.cross(n2Hat, n1Hat), edgeDir), math.dot(n1Hat, n2Hat));

            var n1Scaled = n1 / n1Sq;
            var n2Scaled = n2 / n2Sq;
            gradientC = edgeLength * n1Scaled;
            gradientD = edgeLength * n2Scaled;
            gradientA = math.dot(c - b, edgeDir) * n1Scaled + math.dot(d - b, edgeDir) * n2Scaled;
            gradientB = -math.dot(c - a, edgeDir) * n1Scaled - math.dot(d - a, edgeDir) * n2Scaled;
            return true;
        }
    }
}

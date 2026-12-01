using NUnit.Framework;
using Unity.Mathematics;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothDihedralTests
    {
        private static readonly float3 EdgeStart = new float3(0f, 0f, 0f);
        private static readonly float3 EdgeEnd = new float3(1f, 0f, 0f);
        private static readonly float3 Wing = new float3(0.5f, 1f, 0f);

        [Test]
        public void AFlatPairOfTrianglesHasNoAngle()
        {
            var angle = ClothDihedral.Angle(EdgeStart, EdgeEnd, Wing, new float3(0.5f, -1f, 0f));

            Assert.That(angle, Is.EqualTo(0f).Within(1e-6f));
        }

        [Test]
        public void FoldingTheSecondWingUpOrDownGivesOppositeRightAngles()
        {
            var up = ClothDihedral.Angle(EdgeStart, EdgeEnd, Wing, new float3(0.5f, 0f, 1f));
            var down = ClothDihedral.Angle(EdgeStart, EdgeEnd, Wing, new float3(0.5f, 0f, -1f));

            Assert.That(up, Is.EqualTo(math.PI / 2f).Within(1e-5f));
            Assert.That(down, Is.EqualTo(-math.PI / 2f).Within(1e-5f));
        }

        [Test]
        public void GradientsMatchAFiniteDifferenceAndSumToZero()
        {
            var a = new float3(0.1f, -0.05f, 0.02f);
            var b = new float3(1.1f, 0.1f, -0.1f);
            var c = new float3(0.4f, 0.9f, 0.3f);
            var d = new float3(0.6f, -0.3f, 0.8f);

            Assert.That(ClothDihedral.TryGradients(a, b, c, d, out var angle, out var ga, out var gb, out var gc, out var gd), Is.True);
            Assert.That(angle, Is.EqualTo(ClothDihedral.Angle(a, b, c, d)));

            var sum = ga + gb + gc + gd;
            Assert.That(math.length(sum), Is.LessThan(1e-4f));

            const float h = 1e-3f;
            for (var axis = 0; axis < 3; axis++)
            {
                var step = float3.zero;
                step[axis] = h;
                AssertDerivative(gc[axis], ClothDihedral.Angle(a, b, c + step, d), ClothDihedral.Angle(a, b, c - step, d), h);
                AssertDerivative(gd[axis], ClothDihedral.Angle(a, b, c, d + step), ClothDihedral.Angle(a, b, c, d - step), h);
                AssertDerivative(ga[axis], ClothDihedral.Angle(a + step, b, c, d), ClothDihedral.Angle(a - step, b, c, d), h);
                AssertDerivative(gb[axis], ClothDihedral.Angle(a, b + step, c, d), ClothDihedral.Angle(a, b - step, c, d), h);
            }
        }

        [Test]
        public void ACollapsedTriangleHasNoGradient()
        {
            var collapsed = ClothDihedral.TryGradients(EdgeStart, EdgeEnd, new float3(0.5f, 0f, 0f), Wing, out var angle, out _, out _, out _, out _);

            Assert.That(collapsed, Is.False);
            Assert.That(angle, Is.EqualTo(0f));
        }

        private static void AssertDerivative(float analytic, float plus, float minus, float h)
        {
            Assert.That(analytic, Is.EqualTo((plus - minus) / (2f * h)).Within(2e-2f));
        }
    }
}

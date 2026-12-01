using System;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothConstraintBuilderTests
    {
        private const float _tolerance = 1e-5f;
        private const float _cell = 1f / ClothTestMeshes.DefaultPlaneColumns;

        [Test]
        public void EveryPlaneEdgeGetsAStretchConstraintAtItsLength()
        {
            var constraints = BuildPlane(_ => false);

            Assert.That(constraints.Stretch.Length, Is.EqualTo(72 + 72 + 64));
            var straight = 0;
            var diagonal = 0;
            foreach (var c in constraints.Stretch)
            {
                Assert.That(c.ParticleA, Is.LessThan(c.ParticleB));
                if (Mathf.Abs(c.RestLength - _cell) < _tolerance)
                {
                    straight++;
                }
                else if (Mathf.Abs(c.RestLength - _cell * Mathf.Sqrt(2f)) < _tolerance)
                {
                    diagonal++;
                }
            }

            Assert.That(straight, Is.EqualTo(144));
            Assert.That(diagonal, Is.EqualTo(64));
        }

        [Test]
        public void StretchConstraintsAreOrderedByTheirParticles()
        {
            var constraints = BuildPlane(_ => false);

            Assert.That(constraints.Stretch[0].ParticleA, Is.EqualTo(0));
            Assert.That(constraints.Stretch[0].ParticleB, Is.EqualTo(1));
            Assert.That(constraints.Stretch[0].RestLength, Is.EqualTo(_cell).Within(_tolerance));
            Assert.That(constraints.Stretch[1].ParticleB, Is.EqualTo(9));
            Assert.That(constraints.Stretch[2].ParticleB, Is.EqualTo(10));
            Assert.That(constraints.Stretch[2].RestLength, Is.EqualTo(_cell * Mathf.Sqrt(2f)).Within(_tolerance));
        }

        [Test]
        public void EveryInnerPlaneEdgeGetsAFlatBendConstraint()
        {
            var constraints = BuildPlane(_ => false);

            Assert.That(constraints.Bend.Length, Is.EqualTo(176));
            foreach (var c in constraints.Bend)
            {
                Assert.That(c.RestAngle, Is.EqualTo(Mathf.PI).Within(_tolerance));
            }
        }

        [Test]
        public void ConstraintsBetweenFixedParticlesAreDropped()
        {
            var columns = ClothTestMeshes.DefaultPlaneColumns;
            var constraints = BuildPlane(particle => particle / (columns + 1) <= 1);

            Assert.That(constraints.Stretch.Length, Is.EqualTo(208 - 33));
            Assert.That(constraints.Bend.Length, Is.EqualTo(176 - 15));
            foreach (var c in constraints.Stretch)
            {
                Assert.That(Row(c.ParticleA) > 1 || Row(c.ParticleB) > 1, Is.True);
            }

            foreach (var c in constraints.Bend)
            {
                Assert.That(Row(c.ParticleA) > 1 || Row(c.ParticleB) > 1 || Row(c.ParticleC) > 1 || Row(c.ParticleD) > 1, Is.True);
            }
        }

        [Test]
        public void TheBendAngleIsPiWhenFlatAndSmallerWhenFoldedTowardTheFrontOfTheFirstTriangle()
        {
            var a = Vector3.zero;
            var b = Vector3.right;
            var c = Vector3.up;

            Assert.That(ClothConstraintBuilder.DihedralAngle(a, b, c, new Vector3(0.5f, -1f, 0f)), Is.EqualTo(Mathf.PI).Within(_tolerance));
            Assert.That(ClothConstraintBuilder.DihedralAngle(a, b, c, new Vector3(0.5f, 0f, 1f)), Is.EqualTo(Mathf.PI * 0.5f).Within(_tolerance));
            Assert.That(ClothConstraintBuilder.DihedralAngle(a, b, c, new Vector3(0.5f, 0f, -1f)), Is.EqualTo(Mathf.PI * 1.5f).Within(_tolerance));
        }

        [Test]
        public void AFlatTriangleHasNoBendAngle()
        {
            Assert.That(ClothConstraintBuilder.TryDihedralAngle(Vector3.zero, Vector3.right, new Vector3(2f, 0f, 0f), Vector3.down, out _), Is.False);
            Assert.Throws<ArgumentException>(() => ClothConstraintBuilder.DihedralAngle(Vector3.zero, Vector3.right, new Vector3(2f, 0f, 0f), Vector3.down));
        }

        [Test]
        public void AnEdgeSharedByThreeTrianglesBendsEveryPair()
        {
            var mesh = new ClothParticleMesh(
                new[] { Vector3.zero, Vector3.right, Vector3.up, Vector3.down, Vector3.forward },
                new[] { 0, 1, 2, 1, 0, 3, 1, 0, 4 },
                new[] { 0, 1, 2, 3, 4 });

            var constraints = ClothConstraintBuilder.Build(mesh, new bool[5]);

            Assert.That(constraints.Bend.Length, Is.EqualTo(3));
            Assert.That(constraints.Stretch.Length, Is.EqualTo(7));
        }

        [Test]
        public void TheFixedFlagsMustMatchTheParticles()
        {
            var mesh = new ClothParticleMesh(new[] { Vector3.zero, Vector3.right, Vector3.up }, new[] { 0, 1, 2 }, new[] { 0, 1, 2 });

            Assert.Throws<ArgumentException>(() => ClothConstraintBuilder.Build(mesh, new bool[2]));
        }

        private static int Row(int particle)
        {
            return particle / (ClothTestMeshes.DefaultPlaneColumns + 1);
        }

        private static ClothConstraintSet BuildPlane(Func<int, bool> isFixed)
        {
            var mesh = ClothTestMeshes.CreatePlane();
            try
            {
                var welded = ClothWeld.Weld(mesh.vertices, mesh.triangles, ClothPart.DefaultWeldDistance).Mesh;
                var flags = new bool[welded.ParticleCount];
                for (var i = 0; i < flags.Length; i++)
                {
                    flags[i] = isFixed(i);
                }

                return ClothConstraintBuilder.Build(welded, flags);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }
    }
}

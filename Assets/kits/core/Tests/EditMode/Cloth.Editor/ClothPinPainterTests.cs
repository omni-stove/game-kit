using System;
using GameKit.Cloth.Tests;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Cloth.Editor.Tests
{
    public sealed class ClothPinPainterTests
    {
        private const int Columns = 4;
        private const int Rows = 4;

        [Test]
        public void HeightPinsTheTopRow()
        {
            var mesh = ClothTestMeshes.CreatePlane(Columns, Rows);
            try
            {
                var weights = ClothPinPainter.Paint(mesh, Spec(ClothPinRule.Height, 0.1f, 0f, false));

                Assert.That(weights[ClothTestMeshes.VertexIndex(0, 2, Columns)], Is.EqualTo(ClothPart.FixedWeight));
                Assert.That(weights[ClothTestMeshes.VertexIndex(1, 2, Columns)], Is.EqualTo(ClothPart.FreeWeight));
                Assert.That(weights[ClothTestMeshes.VertexIndex(Rows, 2, Columns)], Is.EqualTo(ClothPart.FreeWeight));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void FlipPinsTheOtherEnd()
        {
            var mesh = ClothTestMeshes.CreatePlane(Columns, Rows);
            try
            {
                var weights = ClothPinPainter.Paint(mesh, Spec(ClothPinRule.Height, 0.1f, 0f, true));

                Assert.That(weights[ClothTestMeshes.VertexIndex(0, 2, Columns)], Is.EqualTo(ClothPart.FreeWeight));
                Assert.That(weights[ClothTestMeshes.VertexIndex(Rows, 2, Columns)], Is.EqualTo(ClothPart.FixedWeight));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void UvVPinsTheRowsWithTheLargestV()
        {
            var mesh = ClothTestMeshes.CreatePlane(Columns, Rows);
            try
            {
                // 行 1 は V が 0.75 で、均すと 0.25 になる。しきい値 0.25 以下なので固定に入る。
                var weights = ClothPinPainter.Paint(mesh, Spec(ClothPinRule.UvV, 0.25f, 0.5f, false));

                Assert.That(weights[ClothTestMeshes.VertexIndex(0, 0, Columns)], Is.EqualTo(ClothPart.FixedWeight));
                Assert.That(weights[ClothTestMeshes.VertexIndex(1, 0, Columns)], Is.EqualTo(ClothPart.FixedWeight));
                Assert.That(weights[ClothTestMeshes.VertexIndex(2, 0, Columns)], Is.EqualTo(0.5f).Within(1e-5f));
                Assert.That(weights[ClothTestMeshes.VertexIndex(3, 0, Columns)], Is.EqualTo(ClothPart.FreeWeight));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void BoneDistanceMeasuresFromTheBoneOfTheTopVertex()
        {
            var mesh = ClothTestMeshes.CreateSkirt();
            try
            {
                var measures = ClothPinPainter.Measure(mesh, ClothPinRule.BoneDistance);
                var segments = ClothTestMeshes.DefaultSkirtSegments;

                Assert.That(measures[ClothTestMeshes.VertexIndex(0, 0, segments)], Is.EqualTo(0f).Within(1e-5f));
                Assert.That(measures[ClothTestMeshes.VertexIndex(ClothTestMeshes.DefaultSkirtRings, 0, segments)], Is.EqualTo(1f).Within(1e-5f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void NoneLeavesThePinsEmpty()
        {
            var mesh = ClothTestMeshes.CreatePlane(1, 1);
            try
            {
                Assert.That(ClothPinPainter.Paint(mesh, Spec(ClothPinRule.None, 0f, 0f, false)), Is.Empty);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void AFlatMeshCannotBePaintedByHeight()
        {
            var mesh = new Mesh
            {
                vertices = new[] { Vector3.zero, Vector3.right, Vector3.forward },
                triangles = new[] { 0, 1, 2 },
            };
            try
            {
                Assert.Throws<InvalidOperationException>(() => ClothPinPainter.Paint(mesh, Spec(ClothPinRule.Height, 0.1f, 0f, false)));
                Assert.Throws<InvalidOperationException>(() => ClothPinPainter.Paint(mesh, Spec(ClothPinRule.BoneDistance, 0.1f, 0f, false)));
                Assert.Throws<InvalidOperationException>(() => ClothPinPainter.Paint(mesh, Spec(ClothPinRule.UvV, 0.1f, 0f, false)));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void ThresholdAndFalloffStayBetweenZeroAndOne()
        {
            var spec = new ClothPinSpec();

            Assert.Throws<ArgumentOutOfRangeException>(() => spec.Threshold = -0.1f);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.Falloff = 1.5f);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.Rule = (ClothPinRule)99);
        }

        private static ClothPinSpec Spec(ClothPinRule rule, float threshold, float falloff, bool flip)
        {
            return new ClothPinSpec { Rule = rule, Threshold = threshold, Falloff = falloff, Flip = flip };
        }
    }
}

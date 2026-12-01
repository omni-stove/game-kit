using System;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Cloth.Editor.Tests
{
    public sealed class ClothBrushTests
    {
        private const float Tolerance = 1e-5f;

        private const float Radius = 0.5f;

        // 中心、半径の半分、ちょうど縁、外の 4 点。距離が float で丸まらないよう 2 の冪で置く。
        private static readonly Vector3[] _line =
        {
            Vector3.zero,
            new Vector3(0.25f, 0f, 0f),
            new Vector3(0.5f, 0f, 0f),
            new Vector3(1f, 0f, 0f),
        };

        private static ClothBrushSettings Brush(float strength, ClothBrushMode mode = ClothBrushMode.Add)
        {
            return new ClothBrushSettings { Radius = Radius, Strength = strength, Mode = mode };
        }

        [Test]
        public void FalloffIsOneAtTheCenterHalfwayAtHalfTheRadiusAndZeroFromTheEdgeOut()
        {
            Assert.That(ClothBrush.Falloff(0f, Radius), Is.EqualTo(1f).Within(Tolerance));
            Assert.That(ClothBrush.Falloff(0.25f, Radius), Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(ClothBrush.Falloff(0.125f, Radius), Is.EqualTo(0.84375f).Within(Tolerance));
            Assert.That(ClothBrush.Falloff(0.5f, Radius), Is.EqualTo(0f));
            Assert.That(ClothBrush.Falloff(1f, Radius), Is.EqualTo(0f));
        }

        [Test]
        public void FalloffRejectsARadiusThatIsNotPositive()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothBrush.Falloff(0f, 0f));
        }

        [Test]
        public void AddingRaisesTheCenterByTheStrengthAndTheMiddleByHalfAndLeavesTheEdgeAndOutside()
        {
            var weights = new[] { 0f, 0f, 0f, 0f };

            var changed = ClothBrush.Paint(_line, weights, Vector3.zero, Brush(0.5f), ClothBrush.TargetWeight(ClothPaintLayer.Range, ClothBrushMode.Add));

            Assert.That(changed, Is.EqualTo(2));
            Assert.That(weights[0], Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(weights[1], Is.EqualTo(0.25f).Within(Tolerance));
            Assert.That(weights[2], Is.EqualTo(0f));
            Assert.That(weights[3], Is.EqualTo(0f));
        }

        [Test]
        public void PaintingAgainMovesTheRestOfTheWayTowardTheTarget()
        {
            var weights = new[] { 0f, 0f, 0f, 0f };
            var brush = Brush(0.5f);

            ClothBrush.Paint(_line, weights, Vector3.zero, brush, 1f);
            ClothBrush.Paint(_line, weights, Vector3.zero, brush, 1f);

            Assert.That(weights[0], Is.EqualTo(0.75f).Within(Tolerance));
            Assert.That(weights[1], Is.EqualTo(0.4375f).Within(Tolerance));
        }

        [Test]
        public void SnappingPutsEveryVertexInsideTheBrushOnTheTargetAndLeavesOutside()
        {
            var weights = new[] { 1f, 1f, 1f, 1f };

            var changed = ClothBrush.Paint(_line, weights, Vector3.zero, Brush(0.5f), 0f, true);

            Assert.That(changed, Is.EqualTo(2));
            Assert.That(weights[0], Is.EqualTo(0f));
            Assert.That(weights[1], Is.EqualTo(0f));
            Assert.That(weights[2], Is.EqualTo(1f));
            Assert.That(weights[3], Is.EqualTo(1f));
        }

        [Test]
        public void FullStrengthSetsTheCenterToTheTarget()
        {
            var weights = new[] { 0.3f, 0.3f, 0.3f, 0.3f };

            ClothBrush.Paint(_line, weights, Vector3.zero, Brush(1f), 1f);

            Assert.That(weights[0], Is.EqualTo(1f));
            Assert.That(weights[1], Is.EqualTo(0.65f).Within(Tolerance));
        }

        [Test]
        public void ErasingLowersTheCenterByTheStrengthAndTheMiddleByHalfAndLeavesTheEdgeAndOutside()
        {
            var weights = new[] { 1f, 1f, 1f, 1f };

            var changed = ClothBrush.Paint(_line, weights, Vector3.zero, Brush(0.5f, ClothBrushMode.Erase),
                ClothBrush.TargetWeight(ClothPaintLayer.Range, ClothBrushMode.Erase));

            Assert.That(changed, Is.EqualTo(2));
            Assert.That(weights[0], Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(weights[1], Is.EqualTo(0.75f).Within(Tolerance));
            Assert.That(weights[2], Is.EqualTo(1f));
            Assert.That(weights[3], Is.EqualTo(1f));
        }

        [Test]
        public void PaintingWhatIsAlreadyAtTheTargetChangesNothing()
        {
            var weights = new[] { 1f, 1f, 1f, 1f };

            Assert.That(ClothBrush.Paint(_line, weights, Vector3.zero, Brush(1f), 1f), Is.EqualTo(0));
        }

        [Test]
        public void ZeroStrengthChangesNothing()
        {
            var weights = new[] { 0f, 0f, 0f, 0f };

            Assert.That(ClothBrush.Paint(_line, weights, Vector3.zero, Brush(0f), 1f), Is.EqualTo(0));
            Assert.That(weights, Is.EqualTo(new[] { 0f, 0f, 0f, 0f }));
        }

        [Test]
        public void TheBrushCenterNeedNotBeOnAVertex()
        {
            var weights = new[] { 0f, 0f, 0f, 0f };

            ClothBrush.Paint(_line, weights, new Vector3(0.75f, 0f, 0f), Brush(1f), 1f);

            Assert.That(weights[0], Is.EqualTo(0f));
            Assert.That(weights[1], Is.EqualTo(0f));
            Assert.That(weights[2], Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(weights[3], Is.EqualTo(0.5f).Within(Tolerance));
        }

        [Test]
        public void PaintRejectsWeightsThatDoNotMatchThePositions()
        {
            Assert.Throws<ArgumentException>(() => ClothBrush.Paint(_line, new float[3], Vector3.zero, Brush(1f), 1f));
        }

        [Test]
        public void PaintRejectsATargetOutsideZeroToOne()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ClothBrush.Paint(_line, new float[4], Vector3.zero, Brush(1f), 1.5f));
        }

        [Test]
        public void RangeAddsTowardMovingAndPinAddsTowardFixed()
        {
            Assert.That(ClothBrush.TargetWeight(ClothPaintLayer.Range, ClothBrushMode.Add), Is.EqualTo(1f));
            Assert.That(ClothBrush.TargetWeight(ClothPaintLayer.Range, ClothBrushMode.Erase), Is.EqualTo(0f));
            Assert.That(ClothBrush.TargetWeight(ClothPaintLayer.Pin, ClothBrushMode.Add), Is.EqualTo(ClothPart.FixedWeight));
            Assert.That(ClothBrush.TargetWeight(ClothPaintLayer.Pin, ClothBrushMode.Erase), Is.EqualTo(ClothPart.FreeWeight));
        }

        [Test]
        public void InvertSwapsAddAndErase()
        {
            Assert.That(ClothBrush.Invert(ClothBrushMode.Add), Is.EqualTo(ClothBrushMode.Erase));
            Assert.That(ClothBrush.Invert(ClothBrushMode.Erase), Is.EqualTo(ClothBrushMode.Add));
        }

        [Test]
        public void ExpandFillsUnpaintedWeightsWithTheFallback()
        {
            Assert.That(ClothBrush.Expand(Array.Empty<float>(), 3, 1f), Is.EqualTo(new[] { 1f, 1f, 1f }));
            Assert.That(ClothBrush.Expand(null, 2, 0f), Is.EqualTo(new[] { 0f, 0f }));
        }

        [Test]
        public void ExpandCopiesPaintedWeightsAndRejectsAnotherCount()
        {
            var painted = new[] { 0.2f, 0.4f };
            var expanded = ClothBrush.Expand(painted, 2, 1f);

            Assert.That(expanded, Is.EqualTo(new[] { 0.2f, 0.4f }));
            Assert.That(expanded, Is.Not.SameAs(painted));
            Assert.Throws<InvalidOperationException>(() => ClothBrush.Expand(painted, 3, 1f));
        }

        [Test]
        public void RaycastHitsTheNearestTriangleFromEitherSide()
        {
            var positions = new[]
            {
                new Vector3(-1f, -1f, 0f), new Vector3(1f, -1f, 0f), new Vector3(0f, 1f, 0f),
                new Vector3(-1f, -1f, 2f), new Vector3(1f, -1f, 2f), new Vector3(0f, 1f, 2f),
            };
            var triangles = new[] { 3, 4, 5, 0, 1, 2 };

            Assert.That(ClothBrush.Raycast(new Ray(new Vector3(0f, 0f, -1f), Vector3.forward), positions, triangles, out var front), Is.True);
            Assert.That(front.Triangle, Is.EqualTo(1));
            Assert.That(front.Distance, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(front.Point.z, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(front.Normal.z, Is.EqualTo(-1f).Within(Tolerance));

            Assert.That(ClothBrush.Raycast(new Ray(new Vector3(0f, 0f, 3f), Vector3.back), positions, triangles, out var back), Is.True);
            Assert.That(back.Triangle, Is.EqualTo(0));
            Assert.That(back.Point.z, Is.EqualTo(2f).Within(Tolerance));
            Assert.That(back.Normal.z, Is.EqualTo(1f).Within(Tolerance));
        }

        [Test]
        public void RaycastMissesBesideAndBehind()
        {
            var positions = new[] { new Vector3(-1f, -1f, 0f), new Vector3(1f, -1f, 0f), new Vector3(0f, 1f, 0f) };
            var triangles = new[] { 0, 1, 2 };

            Assert.That(ClothBrush.Raycast(new Ray(new Vector3(5f, 0f, -1f), Vector3.forward), positions, triangles, out _), Is.False);
            Assert.That(ClothBrush.Raycast(new Ray(new Vector3(0f, 0f, 1f), Vector3.forward), positions, triangles, out _), Is.False);
        }

        [Test]
        public void RaycastRejectsAnIndexPastTheVertices()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                ClothBrush.Raycast(new Ray(Vector3.zero, Vector3.forward), new[] { Vector3.zero, Vector3.right }, new[] { 0, 1, 2 }, out _));
        }

        [Test]
        public void BrushSettingsRejectValuesOutOfRange()
        {
            var brush = new ClothBrushSettings();

            Assert.That(brush.Radius, Is.EqualTo(ClothBrushSettings.DefaultRadius));
            Assert.That(brush.Strength, Is.EqualTo(ClothBrushSettings.DefaultStrength));
            Assert.Throws<ArgumentOutOfRangeException>(() => brush.Radius = 0f);
            Assert.Throws<ArgumentOutOfRangeException>(() => brush.Strength = 1.1f);
            Assert.Throws<ArgumentOutOfRangeException>(() => brush.Mode = (ClothBrushMode)7);
        }

        [Test]
        public void PinColorsGoFromBlueWhenFixedToRedWhenFree()
        {
            AssertColor(ClothPaintColors.For(ClothPaintLayer.Pin, ClothPart.FixedWeight), ClothPaintColors.Fixed);
            AssertColor(ClothPaintColors.For(ClothPaintLayer.Pin, ClothPart.FreeWeight), ClothPaintColors.Free);
            Assert.That(ClothPaintColors.Fixed.b, Is.GreaterThan(ClothPaintColors.Fixed.r));
            Assert.That(ClothPaintColors.Free.r, Is.GreaterThan(ClothPaintColors.Free.b));

            var range = ClothPaintColors.For(ClothPaintLayer.Range, new[] { 0f, 1f });
            Assert.That(range.Length, Is.EqualTo(2));
            AssertColor(range[0], ClothPaintColors.RangeOff);
            AssertColor(range[1], ClothPaintColors.RangeOn);
        }

        private static void AssertColor(Color actual, Color expected)
        {
            Assert.That(actual.r, Is.EqualTo(expected.r).Within(Tolerance));
            Assert.That(actual.g, Is.EqualTo(expected.g).Within(Tolerance));
            Assert.That(actual.b, Is.EqualTo(expected.b).Within(Tolerance));
            Assert.That(actual.a, Is.EqualTo(expected.a).Within(Tolerance));
        }
    }
}

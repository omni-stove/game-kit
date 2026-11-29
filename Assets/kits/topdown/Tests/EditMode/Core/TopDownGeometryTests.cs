using System;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace TopDown.Core.Tests
{
    // Unity の EditMode テストと dotnet/TopDown.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TopDownGeometryTests
    {
        [Test]
        public void FlatDropsTheHeightAndPlanarDistanceIgnoresIt()
        {
            Assert.That(TopDownGeometry.Flat(new Vector3(1f, 5f, -2f)), Is.EqualTo(new Vector3(1f, 0f, -2f)));
            Assert.That(TopDownGeometry.PlanarDistance(new Vector3(0f, 5f, 0f), new Vector3(3f, -2f, 4f)), Is.EqualTo(5f).Within(1e-5f));
            Assert.That(TopDownGeometry.PlanarDistance(new Vector3(1f, 0f, 1f), new Vector3(1f, 9f, 1f)), Is.Zero);
        }

        [Test]
        public void TryDirectionGivesAFlatUnitVector()
        {
            Assert.That(TopDownGeometry.TryDirection(new Vector3(3f, 7f, 4f), out var direction), Is.True);
            Assert.That(direction.X, Is.EqualTo(0.6f).Within(1e-5f));
            Assert.That(direction.Y, Is.Zero);
            Assert.That(direction.Z, Is.EqualTo(0.8f).Within(1e-5f));
        }

        [Test]
        public void TryDirectionTakesTheShortestAndLongestLengthsItCanMeasure()
        {
            Assert.That(TopDownGeometry.TryDirection(new Vector3(1e-3f, 0f, 0f), out var shortest), Is.True);
            Assert.That(shortest.X, Is.EqualTo(1f).Within(1e-5f));

            Assert.That(TopDownGeometry.TryDirection(new Vector3(0f, 0f, -1e19f), out var longest), Is.True);
            Assert.That(longest.Z, Is.EqualTo(-1f).Within(1e-5f));
        }

        [Test]
        public void TryDirectionRefusesNoLengthTooShortALengthAndNonFiniteValues()
        {
            AssertNoDirection(Vector3.Zero);
            AssertNoDirection(new Vector3(0f, 3f, 0f));
            AssertNoDirection(new Vector3(1e-5f, 0f, 0f));
            AssertNoDirection(new Vector3(float.NaN, 0f, 1f));
            AssertNoDirection(new Vector3(float.PositiveInfinity, 0f, 0f));
        }

        [Test]
        public void OnFloorPutsAFloorPointAtAHeight()
        {
            Assert.That(TopDownGeometry.OnFloor(new Vector2(2f, -3f), 0.5f), Is.EqualTo(new Vector3(2f, 0.5f, -3f)));
            Assert.That(TopDownGeometry.OnFloor(Vector2.Zero, 0f), Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void FiniteReturnsFiniteValuesAndNamesTheParamOfOthers()
        {
            Assert.That(TopDownGeometry.Finite(new Vector3(float.MaxValue, -1f, 0f), "offset"), Is.EqualTo(new Vector3(float.MaxValue, -1f, 0f)));
            Assert.That(TopDownGeometry.Finite(new Vector2(-float.MaxValue, 2f), "spawn"), Is.EqualTo(new Vector2(-float.MaxValue, 2f)));

            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => TopDownGeometry.Finite(new Vector3(0f, float.NaN, 0f), "offset")).ParamName, Is.EqualTo("offset"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => TopDownGeometry.Finite(new Vector3(0f, 0f, float.NegativeInfinity), "offset")).ParamName, Is.EqualTo("offset"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => TopDownGeometry.Finite(new Vector2(float.NaN, 0f), "spawn")).ParamName, Is.EqualTo("spawn"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => TopDownGeometry.Finite(new Vector2(0f, float.PositiveInfinity), "spawn")).ParamName, Is.EqualTo("spawn"));
        }

        // float に収まらない数は、無限大に読む環境と読めないと断る環境がある。どちらでもその項目 (か、その要素) の誤りになればよい。
        [Test]
        public void APointTooLargeForAFloatIsRefusedWhereItIsWritten()
        {
            var camera = Assert.Throws<TuningJsonException>(() => TopDownSpecJson.Parse("{ \"cameraOffset\": [0, 1e39, -7] }", "tuning.json"));
            Assert.That(camera.Item, Does.StartWith(TopDownSpecJson.CameraOffsetItem));

            var spawn = Assert.Throws<TuningJsonException>(() => TopDownLayoutJson.Parse("{ \"playerSpawn\": [-1e39, 0] }", "rooms.json"));
            Assert.That(spawn.Item, Does.StartWith(TopDownLayoutJson.PlayerSpawnItem));
        }

        private static void AssertNoDirection(Vector3 value)
        {
            Assert.That(TopDownGeometry.TryDirection(value, out var direction), Is.False, value.ToString());
            Assert.That(direction, Is.EqualTo(Vector3.Zero));
        }
    }
}

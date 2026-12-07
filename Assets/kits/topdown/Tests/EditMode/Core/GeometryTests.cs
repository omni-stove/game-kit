using System;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace TopDown.Core.Tests
{
    // Unity の EditMode テストと dotnet/TopDown.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class GeometryTests
    {
        [Test]
        public void OnFloorPutsAFloorPointAtAHeight()
        {
            Assert.That(Geometry.OnFloor(new Vector2(2f, -3f), 0.5f), Is.EqualTo(new Vector3(2f, 0.5f, -3f)));
            Assert.That(Geometry.OnFloor(Vector2.Zero, 0f), Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void FiniteReturnsFiniteFloorPointsAndNamesTheParamOfOthers()
        {
            Assert.That(Geometry.Finite(new Vector2(-float.MaxValue, 2f), "spawn"), Is.EqualTo(new Vector2(-float.MaxValue, 2f)));

            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => Geometry.Finite(new Vector2(float.NaN, 0f), "spawn")).ParamName, Is.EqualTo("spawn"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => Geometry.Finite(new Vector2(0f, float.PositiveInfinity), "spawn")).ParamName, Is.EqualTo("spawn"));
            Assert.That(
                Assert.Throws<ArgumentOutOfRangeException>(() => Geometry.Finite(new Vector2(float.NegativeInfinity, 0f), "spawn")).Message,
                Does.StartWith("spawn must be finite"));
        }

        // float に収まらない数は、無限大に読む環境と読めないと断る環境がある。どちらでもその項目 (か、その要素) の誤りになればよい。
        [Test]
        public void APointTooLargeForAFloatIsRefusedWhereItIsWritten()
        {
            var camera = Assert.Throws<TuningJsonException>(() => SpecJson.Parse("{ \"cameraOffset\": [0, 1e39, -7] }", "tuning.json"));
            Assert.That(camera.Item, Does.StartWith(SpecJson.CameraOffsetItem));

            var spawn = Assert.Throws<TuningJsonException>(() => LayoutJson.Parse("{ \"playerSpawn\": [-1e39, 0] }", "rooms.json"));
            Assert.That(spawn.Item, Does.StartWith(LayoutJson.PlayerSpawnItem));
        }

        [Test]
        public void AFloorPointIsWrittenAsXAndZ()
        {
            var spawn = Assert.Throws<TuningJsonException>(() => LayoutJson.Parse("{ \"playerSpawn\": [1, 2, 3] }", "rooms.json"));
            Assert.That(spawn.Item, Is.EqualTo(LayoutJson.PlayerSpawnItem));
            Assert.That(spawn.Message, Does.Contain("must be an array of 2 numbers (x, z), but is"));

            var position = Assert.Throws<TuningJsonException>(() => LayoutJson.Parse(
                "{ \"rooms\": [ { \"id\": \"a\", \"width\": 10, \"length\": 10, \"enemies\": [ { \"kind\": \"grunt\", \"position\": 1 } ] } ] }", "rooms.json"));
            Assert.That(position.Item, Is.EqualTo("rooms[0].enemies[0].position"));
            Assert.That(position.Message, Does.Contain("must be an array of 2 numbers (x, z), but is"));
        }
    }
}

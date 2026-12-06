using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CameraFollowJsonTests
    {
        private const string _source = "camera-follow.json";

        private static readonly string[] _expectedItemNames =
        {
            "halfLifeSeconds",
            "deadZoneX",
            "deadZoneY",
            "deadZoneZ",
            "lookaheadSeconds",
            "lookaheadMaxDistance",
            "lookaheadChangeSpeed",
            "maxLagDistance",
        };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = CameraFollowJson.Parse(
                "{\"halfLifeSeconds\": 0.35, \"deadZoneX\": 1.5, \"deadZoneY\": 0.75, \"deadZoneZ\": 0.25,"
                + " \"lookaheadSeconds\": 0.4, \"lookaheadMaxDistance\": 3, \"lookaheadChangeSpeed\": 12, \"maxLagDistance\": 20}",
                _source);

            Assert.That(spec.HalfLifeSeconds, Is.EqualTo(0.35f));
            Assert.That(spec.DeadZoneX, Is.EqualTo(1.5f));
            Assert.That(spec.DeadZoneY, Is.EqualTo(0.75f));
            Assert.That(spec.DeadZoneZ, Is.EqualTo(0.25f));
            Assert.That(spec.LookaheadSeconds, Is.EqualTo(0.4f));
            Assert.That(spec.LookaheadMaxDistance, Is.EqualTo(3f));
            Assert.That(spec.LookaheadChangeSpeed, Is.EqualTo(12f));
            Assert.That(spec.MaxLagDistance, Is.EqualTo(20f));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var empty = CameraFollowJson.Parse("{}", _source);

            Assert.That(empty.HalfLifeSeconds, Is.EqualTo(0.2f));
            Assert.That(empty.DeadZoneX, Is.Zero);
            Assert.That(empty.DeadZoneY, Is.Zero);
            Assert.That(empty.DeadZoneZ, Is.Zero);
            Assert.That(empty.LookaheadSeconds, Is.EqualTo(0.25f));
            Assert.That(empty.LookaheadMaxDistance, Is.EqualTo(2f));
            Assert.That(empty.LookaheadChangeSpeed, Is.EqualTo(6f));
            Assert.That(empty.MaxLagDistance, Is.EqualTo(8f));

            var partial = CameraFollowJson.Parse("{\"deadZoneY\": 1}", _source);

            Assert.That(partial.DeadZoneY, Is.EqualTo(1f));
            Assert.That(partial.HalfLifeSeconds, Is.EqualTo(CameraFollowSpec.DefaultHalfLifeSeconds));
        }

        [Test]
        public void ZeroTurnsTheSpringTheDeadZoneAndTheLookaheadOff()
        {
            var spec = CameraFollowJson.Parse(
                "{\"halfLifeSeconds\": 0, \"deadZoneX\": 0, \"lookaheadSeconds\": 0, \"lookaheadMaxDistance\": 0}", _source);

            Assert.That(spec.HalfLifeSeconds, Is.Zero);
            Assert.That(spec.DeadZoneX, Is.Zero);
            Assert.That(spec.LookaheadSeconds, Is.Zero);
            Assert.That(spec.LookaheadMaxDistance, Is.Zero);
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(CameraFollowJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(CameraFollowJson.ResourcePath, Is.EqualTo("Tuning/camera-follow"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var negativeHalfLife = Reject("{\"halfLifeSeconds\": -0.1}");
            var negativeDeadZone = Reject("{\"deadZoneY\": -1}");
            var hugeDeadZone = Reject("{\"deadZoneZ\": 1e39}");
            var negativeLookahead = Reject("{\"lookaheadSeconds\": -1}");
            var negativeMax = Reject("{\"lookaheadMaxDistance\": -2}");
            var zeroChangeSpeed = Reject("{\"lookaheadChangeSpeed\": 0}");
            var zeroLag = Reject("{\"maxLagDistance\": 0}");
            var textHalfLife = Reject("{\"halfLifeSeconds\": \"fast\"}");
            var nullDeadZone = Reject("{\"deadZoneX\": null}");
            var unknown = Reject("{\"deadZone\": 1}");

            Assert.That(negativeHalfLife.Item, Is.EqualTo("halfLifeSeconds"));
            Assert.That(negativeHalfLife.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(negativeDeadZone.Item, Is.EqualTo("deadZoneY"));
            Assert.That(hugeDeadZone.Item, Is.EqualTo("deadZoneZ"));
            Assert.That(negativeLookahead.Item, Is.EqualTo("lookaheadSeconds"));
            Assert.That(negativeMax.Item, Is.EqualTo("lookaheadMaxDistance"));
            Assert.That(zeroChangeSpeed.Item, Is.EqualTo("lookaheadChangeSpeed"));
            Assert.That(zeroChangeSpeed.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(zeroLag.Item, Is.EqualTo("maxLagDistance"));
            Assert.That(textHalfLife.Item, Is.EqualTo("halfLifeSeconds"));
            Assert.That(nullDeadZone.Item, Is.EqualTo("deadZoneX"));
            Assert.That(unknown.Item, Is.EqualTo("deadZone"));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => CameraFollowJson.Parse("{\"halfLifeSeconds\": ", _source));
            Assert.Throws<TuningJsonException>(() => CameraFollowJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => CameraFollowJson.Parse(null, _source));
        }

        [Test]
        public void TheSpecRefusesBadValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraFollowSpec(halfLifeSeconds: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraFollowSpec(halfLifeSeconds: float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraFollowSpec(deadZoneX: -0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraFollowSpec(lookaheadMaxDistance: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraFollowSpec(lookaheadChangeSpeed: float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CameraFollowSpec(maxLagDistance: -1f));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => CameraFollowJson.Parse(json, _source));
        }
    }
}

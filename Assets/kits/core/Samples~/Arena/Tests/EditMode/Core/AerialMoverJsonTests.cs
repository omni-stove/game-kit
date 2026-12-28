using System;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Samples.Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class AerialMoverJsonTests
    {
        private const string _source = "aerial-mover.json";

        private static readonly string[] _expectedItemNames =
        {
            "gravity",
            "airDashSeconds",
            "radius",
            "height",
            "lockOn",
            "walkSpeedStat",
            "jumpCountStat",
            "jumpPowerStat",
            "airDashSpeedStat",
            "airDashCountStat",
            "landingLagSecondsStat",
        };

        private static readonly string[] _expectedLockOnItemNames = { "lockOnSeconds", "coneDegrees", "range" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = AerialMoverJson.Parse(
                "{ \"gravity\": 30, \"airDashSeconds\": 0.5, \"radius\": 0.6, \"height\": 2.4,"
                + " \"lockOn\": { \"lockOnSeconds\": 0.1, \"coneDegrees\": 45, \"range\": 50 },"
                + " \"walkSpeedStat\": \"pace\", \"jumpCountStat\": \" hops \", \"jumpPowerStat\": \"spring\","
                + " \"airDashSpeedStat\": \"boost\", \"airDashCountStat\": \"boosts\", \"landingLagSecondsStat\": \"recovery\" }",
                _source);

            Assert.That(spec.Gravity, Is.EqualTo(30f));
            Assert.That(spec.AirDashSeconds, Is.EqualTo(0.5f));
            Assert.That(spec.Radius, Is.EqualTo(0.6f));
            Assert.That(spec.Height, Is.EqualTo(2.4f));
            Assert.That(spec.LockOn.LockOnSeconds, Is.EqualTo(0.1f));
            Assert.That(spec.LockOn.ConeDegrees, Is.EqualTo(45f));
            Assert.That(spec.LockOn.Range, Is.EqualTo(50f));
            Assert.That(spec.WalkSpeedStat, Is.EqualTo("pace"));
            Assert.That(spec.JumpCountStat, Is.EqualTo("hops"));
            Assert.That(spec.JumpPowerStat, Is.EqualTo("spring"));
            Assert.That(spec.AirDashSpeedStat, Is.EqualTo("boost"));
            Assert.That(spec.AirDashCountStat, Is.EqualTo("boosts"));
            Assert.That(spec.LandingLagSecondsStat, Is.EqualTo("recovery"));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var spec = AerialMoverJson.Parse("{}", _source);

            Assert.That(spec.Gravity, Is.EqualTo(AerialMoverSpec.DefaultGravity));
            Assert.That(spec.AirDashSeconds, Is.EqualTo(AerialMoverSpec.DefaultAirDashSeconds));
            Assert.That(spec.Radius, Is.EqualTo(AerialMoverSpec.DefaultRadius));
            Assert.That(spec.Height, Is.EqualTo(AerialMoverSpec.DefaultHeight));
            Assert.That(spec.LockOn, Is.SameAs(AerialMoverSpec.DefaultLockOn));
            Assert.That(spec.WalkSpeedStat, Is.EqualTo("walkSpeed"));
            Assert.That(spec.JumpCountStat, Is.EqualTo("jumpCount"));
            Assert.That(spec.JumpPowerStat, Is.EqualTo("jumpPower"));
            Assert.That(spec.AirDashSpeedStat, Is.EqualTo("airDashSpeed"));
            Assert.That(spec.AirDashCountStat, Is.EqualTo("airDashCount"));
            Assert.That(spec.LandingLagSecondsStat, Is.EqualTo("landingLagSeconds"));
        }

        [Test]
        public void ALockOnWithOnlySomeItemsKeepsTheRestOfTheDefault()
        {
            var spec = AerialMoverJson.Parse("{ \"lockOn\": { \"coneDegrees\": 30 } }", _source);

            Assert.That(spec.LockOn.ConeDegrees, Is.EqualTo(30f));
            Assert.That(spec.LockOn.LockOnSeconds, Is.EqualTo(AerialMoverSpec.DefaultLockOnSeconds));
            Assert.That(spec.LockOn.Range, Is.EqualTo(AerialMoverSpec.DefaultLockOnRange));
        }

        [Test]
        public void TheItemNamesAreTheSpecArguments()
        {
            Assert.That(AerialMoverJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(AerialMoverJson.LockOnItemNames, Is.EqualTo(_expectedLockOnItemNames));
            Assert.That(AerialMoverJson.ResourcePath, Is.EqualTo("Tuning/aerial-mover"));
        }

        [TestCase("{ \"gravity\": 0 }", "gravity")]
        [TestCase("{ \"airDashSeconds\": -1 }", "airDashSeconds")]
        [TestCase("{ \"radius\": 0 }", "radius")]
        [TestCase("{ \"radius\": 1, \"height\": 1.5 }", "height")]
        [TestCase("{ \"jumpCountStat\": \" \" }", "jumpCountStat")]
        [TestCase("{ \"walkSpeedStat\": 3 }", "walkSpeedStat")]
        [TestCase("{ \"lockOn\": { \"lockOnSeconds\": -0.1 } }", "lockOn.lockOnSeconds")]
        [TestCase("{ \"lockOn\": { \"coneDegrees\": 0 } }", "lockOn.coneDegrees")]
        [TestCase("{ \"lockOn\": { \"range\": 0 } }", "lockOn.range")]
        [TestCase("{ \"lockOn\": { \"cone\": 30 } }", "lockOn.cone")]
        [TestCase("{ \"jumpCount\": 3 }", "jumpCount")]
        public void ABadItemIsRejectedByItsPath(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => AerialMoverJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
        }

        [Test]
        public void AnOutOfRangeValueKeepsTheSpecError()
        {
            var e = Assert.Throws<TuningJsonException>(() => AerialMoverJson.Parse("{ \"gravity\": -1 }", _source));

            Assert.That(e.Message, Does.StartWith("aerial mover JSON 'aerial-mover.json' item 'gravity' is invalid: "));
            Assert.That(e.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void ReadingAnEmbeddedItemFallsBackWhenItIsLeftOut()
        {
            var fallback = new AerialMoverSpec(gravity: 30f);

            var missing = SpecJsonReader.Read("{}", _source, "game JSON", new[] { AerialMoverJson.Item }, fields => AerialMoverJson.Read(fields, fallback));
            var written = SpecJsonReader.Read(
                "{ \"aerialMover\": { \"airDashSeconds\": 0.5 } }",
                _source,
                "game JSON",
                new[] { AerialMoverJson.Item },
                fields => AerialMoverJson.Read(fields, fallback));

            Assert.That(missing, Is.SameAs(fallback));
            Assert.That(written.Gravity, Is.EqualTo(30f), "an item left out keeps the fallback, not the kit default");
            Assert.That(written.AirDashSeconds, Is.EqualTo(0.5f));
        }

        [Test]
        public void AnEmbeddedBadItemIsRejectedByItsPath()
        {
            var e = Assert.Throws<TuningJsonException>(() => SpecJsonReader.Read(
                "{ \"aerialMover\": { \"height\": 0 } }",
                _source,
                "game JSON",
                new[] { AerialMoverJson.Item },
                fields => AerialMoverJson.Read(fields, AerialMoverSpec.Default)));

            Assert.That(e.Item, Is.EqualTo("aerialMover.height"));
        }

        [Test]
        public void NullArgumentsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => AerialMoverJson.Parse(null, _source));
            Assert.Throws<ArgumentNullException>(() => AerialMoverJson.Read(null, AerialMoverSpec.Default));
        }

        [Test]
        public void BrokenJsonIsRejected()
        {
            Assert.Throws<TuningJsonException>(() => AerialMoverJson.Parse("{ \"gravity\": ", _source));
        }
    }
}

using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SquadOrderJsonTests
    {
        private static readonly string[] _expectedItemNames =
            { "holdSeconds", "maxDistance", "enemyAimToleranceDegrees", "nearbyRadius", "followDistance", "leashDistance" };

        [Test]
        public void EveryItemIsRead()
        {
            var spec = SquadOrderJson.Parse(
                "{ \"holdSeconds\": 1.5, \"maxDistance\": 80, \"enemyAimToleranceDegrees\": 5, "
                + "\"nearbyRadius\": 20, \"followDistance\": 4, \"leashDistance\": 25 }",
                "squad.json");

            Assert.That(spec.HoldSeconds, Is.EqualTo(1.5f));
            Assert.That(spec.MaxDistance, Is.EqualTo(80f));
            Assert.That(spec.EnemyAimToleranceDegrees, Is.EqualTo(5f));
            Assert.That(spec.NearbyRadius, Is.EqualTo(20f));
            Assert.That(spec.FollowDistance, Is.EqualTo(4f));
            Assert.That(spec.LeashDistance, Is.EqualTo(25f));
            Assert.That(spec.Aim.MaxDistance, Is.EqualTo(80f));
            Assert.That(spec.Aim.EnemyAimToleranceDegrees, Is.EqualTo(5f));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var spec = SquadOrderJson.Parse("{ \"holdSeconds\": 1.5 }", "squad.json");

            Assert.That(spec.HoldSeconds, Is.EqualTo(1.5f));
            Assert.That(spec.MaxDistance, Is.EqualTo(150f));
            Assert.That(spec.EnemyAimToleranceDegrees, Is.EqualTo(3f));
            Assert.That(spec.NearbyRadius, Is.EqualTo(30f));
            Assert.That(spec.FollowDistance, Is.EqualTo(3f));
            Assert.That(spec.LeashDistance, Is.EqualTo(15f));
        }

        [Test]
        public void AnEmptyObjectIsTheDefaults()
        {
            var spec = SquadOrderJson.Parse("{}", "squad.json");

            Assert.That(spec.HoldSeconds, Is.EqualTo(0.5f));
            Assert.That(spec.MaxDistance, Is.EqualTo(150f));
            Assert.That(spec.EnemyAimToleranceDegrees, Is.EqualTo(3f));
            Assert.That(spec.NearbyRadius, Is.EqualTo(30f));
            Assert.That(spec.FollowDistance, Is.EqualTo(3f));
            Assert.That(spec.LeashDistance, Is.EqualTo(15f));
        }

        [Test]
        public void TheItemNamesAreTheSpecArguments()
        {
            Assert.That(
                SquadOrderJson.ItemNames,
                Is.EqualTo(_expectedItemNames));
        }

        [Test]
        public void AnOutOfRangeValueNamesItsItem()
        {
            var e = Assert.Throws<TuningJsonException>(() => SquadOrderJson.Parse("{ \"holdSeconds\": 0 }", "squad.json"));

            Assert.That(e.Item, Is.EqualTo("holdSeconds"));
            Assert.That(e.Message, Does.StartWith("squad JSON 'squad.json' item 'holdSeconds' is invalid: "));
            Assert.That(e.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void ALeashShorterThanTheFollowDistanceNamesTheLeash()
        {
            var e = Assert.Throws<TuningJsonException>(
                () => SquadOrderJson.Parse("{ \"followDistance\": 10, \"leashDistance\": 5 }", "squad.json"));

            Assert.That(e.Item, Is.EqualTo("leashDistance"));
        }

        [Test]
        public void AnAimToleranceOfNinetyDegreesIsRejected()
        {
            var e = Assert.Throws<TuningJsonException>(() => SquadOrderJson.Parse("{ \"enemyAimToleranceDegrees\": 90 }", "squad.json"));

            Assert.That(e.Item, Is.EqualTo("enemyAimToleranceDegrees"));
        }

        [Test]
        public void AnUnknownItemIsRejected()
        {
            var e = Assert.Throws<TuningJsonException>(() => SquadOrderJson.Parse("{ \"holdSecond\": 1 }", "squad.json"));

            Assert.That(e.Item, Is.EqualTo("holdSecond"));
            Assert.That(e.Message, Does.Contain("unknown item 'holdSecond'"));
        }

        [Test]
        public void AWrongTypeIsRejected()
        {
            var e = Assert.Throws<TuningJsonException>(() => SquadOrderJson.Parse("{ \"nearbyRadius\": \"far\" }", "squad.json"));

            Assert.That(e.Item, Is.EqualTo("nearbyRadius"));
        }

        [Test]
        public void BrokenJsonIsRejected()
        {
            var e = Assert.Throws<TuningJsonException>(() => SquadOrderJson.Parse("{ \"holdSeconds\": ", "squad.json"));

            Assert.That(e.Message, Does.StartWith("squad JSON 'squad.json' is not valid JSON: "));
        }

        [Test]
        public void ANullTextIsRejected()
        {
            Assert.Throws<ArgumentNullException>(() => SquadOrderJson.Parse(null, "squad.json"));
        }

        [Test]
        public void AnUnnamedSourceIsNamedByItsKind()
        {
            var e = Assert.Throws<TuningJsonException>(() => SquadOrderJson.Parse("[]", null));

            Assert.That(e.Message, Does.Contain("(unnamed squad JSON)"));
        }
    }
}

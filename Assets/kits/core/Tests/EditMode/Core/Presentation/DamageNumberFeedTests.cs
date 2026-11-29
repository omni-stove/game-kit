using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class DamageNumberFeedTests
    {
        private static readonly DamageNumberSettings _settings = new DamageNumberSettings(1f, 40f, 0.5f, 3);

        private static readonly Vector3 _point = new Vector3(1f, 2f, 3f);

        private static int Hit(DamageNumberFeed feed, int damage, bool critical = false, bool killed = false)
        {
            return feed.Add(damage, critical, killed, _point);
        }

        [Test]
        public void AddedNumbersCarryTheHitAndGetIncreasingIds()
        {
            var feed = new DamageNumberFeed(_settings);

            var first = Hit(feed, 25);
            var second = Hit(feed, 100, critical: true, killed: true);

            Assert.That(first, Is.EqualTo(1));
            Assert.That(second, Is.EqualTo(2));
            Assert.That(feed.Numbers.Count, Is.EqualTo(2));
            Assert.That(feed.Numbers[0].Id, Is.EqualTo(1));
            Assert.That(feed.Numbers[0].Damage, Is.EqualTo(25));
            Assert.That(feed.Numbers[0].Critical, Is.False);
            Assert.That(feed.Numbers[0].Killed, Is.False);
            Assert.That(feed.Numbers[0].Point, Is.EqualTo(_point));
            Assert.That(feed.Numbers[0].AgeSeconds, Is.EqualTo(0f));
            Assert.That(feed.Numbers[1].Id, Is.EqualTo(2));
            Assert.That(feed.Numbers[1].Critical, Is.True);
            Assert.That(feed.Numbers[1].Killed, Is.True);
        }

        [Test]
        public void ANumberWithoutAPointKeepsItEmpty()
        {
            var feed = new DamageNumberFeed(_settings);

            feed.Add(10, critical: false, killed: false);

            Assert.That(feed.Numbers[0].Point, Is.Null);
        }

        [TestCase(0)]
        [TestCase(-5)]
        public void AHitWithoutDamageShowsNothing(int damage)
        {
            var feed = new DamageNumberFeed(_settings);

            Assert.That(Hit(feed, damage), Is.EqualTo(0));
            Assert.That(feed.Numbers.Count, Is.EqualTo(0));
        }

        [Test]
        public void TheOldestNumberGoesWhenTheLimitIsPassed()
        {
            var feed = new DamageNumberFeed(_settings);

            Hit(feed, 1);
            Hit(feed, 2);
            Hit(feed, 3);
            Hit(feed, 4);

            Assert.That(feed.Numbers.Count, Is.EqualTo(3));
            Assert.That(feed.Numbers[0].Damage, Is.EqualTo(2));
            Assert.That(feed.Numbers[2].Damage, Is.EqualTo(4));
        }

        [Test]
        public void ANumberRisesFadesInItsLastHalfAndGoesAfterItsLifetime()
        {
            var feed = new DamageNumberFeed(_settings);
            Hit(feed, 10);

            Assert.That(feed.Rise(feed.Numbers[0]), Is.EqualTo(0f));
            Assert.That(feed.Opacity(feed.Numbers[0]), Is.EqualTo(1f));

            feed.Tick(0.25f);
            Assert.That(feed.Rise(feed.Numbers[0]), Is.EqualTo(10f).Within(1e-4f));
            Assert.That(feed.Opacity(feed.Numbers[0]), Is.EqualTo(1f));

            feed.Tick(0.5f);
            Assert.That(feed.Rise(feed.Numbers[0]), Is.EqualTo(30f).Within(1e-4f));
            Assert.That(feed.Opacity(feed.Numbers[0]), Is.EqualTo(0.5f).Within(1e-4f));

            feed.Tick(0.25f);
            Assert.That(feed.Numbers.Count, Is.EqualTo(0));
        }

        [Test]
        public void TickKeepsWhatTheHitCarried()
        {
            var feed = new DamageNumberFeed(_settings);
            Hit(feed, 42, critical: true, killed: true);

            feed.Tick(0.3f);

            var number = feed.Numbers[0];
            Assert.That(number.Id, Is.EqualTo(1));
            Assert.That(number.Damage, Is.EqualTo(42));
            Assert.That(number.Critical, Is.True);
            Assert.That(number.Killed, Is.True);
            Assert.That(number.Point, Is.EqualTo(_point));
            Assert.That(number.AgeSeconds, Is.EqualTo(0.3f).Within(1e-6f));
        }

        [Test]
        public void WithoutAFadeTheNumberStaysOpaque()
        {
            var feed = new DamageNumberFeed(new DamageNumberSettings(1f, 0f, 0f, 1));
            Hit(feed, 10);

            feed.Tick(0.9f);

            Assert.That(feed.Opacity(feed.Numbers[0]), Is.EqualTo(1f));
            Assert.That(feed.Rise(feed.Numbers[0]), Is.EqualTo(0f));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void TickIgnoresANonPositiveOrNonFiniteStep(float delta)
        {
            var feed = new DamageNumberFeed(_settings);
            Hit(feed, 10);

            feed.Tick(delta);

            Assert.That(feed.Numbers[0].AgeSeconds, Is.EqualTo(0f));
        }

        [Test]
        public void ClearRemovesEveryNumber()
        {
            var feed = new DamageNumberFeed(_settings);
            Hit(feed, 10);
            Hit(feed, 20);

            feed.Clear();

            Assert.That(feed.Numbers.Count, Is.EqualTo(0));
        }

        [Test]
        public void TheDefaultsMatchTheirConstants()
        {
            var settings = DamageNumberSettings.Default;

            Assert.That(settings.LifetimeSeconds, Is.EqualTo(0.8f));
            Assert.That(settings.RiseDistance, Is.EqualTo(48f));
            Assert.That(settings.FadeFraction, Is.EqualTo(0.5f));
            Assert.That(settings.MaxCount, Is.EqualTo(24));
        }

        [Test]
        public void SettingsRejectOutOfRangeValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DamageNumberSettings(0f, 1f, 0.5f, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DamageNumberSettings(float.NaN, 1f, 0.5f, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DamageNumberSettings(1f, -1f, 0.5f, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DamageNumberSettings(1f, 1f, 1.5f, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DamageNumberSettings(1f, 1f, -0.1f, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DamageNumberSettings(1f, 1f, 0.5f, 0));
            Assert.Throws<ArgumentNullException>(() => new DamageNumberFeed(null));
        }
    }
}

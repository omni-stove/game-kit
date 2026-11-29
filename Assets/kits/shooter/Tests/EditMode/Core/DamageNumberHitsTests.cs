using System;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class DamageNumberHitsTests
    {
        private static readonly DamageNumberSettings _settings = new DamageNumberSettings(1f, 40f, 0.5f, 8);

        [TestCase(HitZone.Body, false)]
        [TestCase(HitZone.Limb, false)]
        [TestCase(HitZone.Head, true)]
        [TestCase(HitZone.WeakPoint, true)]
        public void HeadsAndWeakPointsAreCritical(HitZone zone, bool critical)
        {
            Assert.That(DamageNumberHits.IsCritical(zone), Is.EqualTo(critical));
        }

        [Test]
        public void AConfirmedHitBecomesANumberWithItsDamageKillAndPoint()
        {
            var feed = new DamageNumberFeed(_settings);

            var first = feed.Add(new HitConfirm(25, HitZone.Body, false, false, new Vector3(1f, 2f, 3f)));
            var second = feed.Add(new HitConfirm(100, HitZone.Head, true, false));

            Assert.That(first, Is.EqualTo(1));
            Assert.That(second, Is.EqualTo(2));
            Assert.That(feed.Numbers[0].Damage, Is.EqualTo(25));
            Assert.That(feed.Numbers[0].Critical, Is.False);
            Assert.That(feed.Numbers[0].Killed, Is.False);
            Assert.That(feed.Numbers[0].Point, Is.EqualTo(new Vector3(1f, 2f, 3f)));
            Assert.That(feed.Numbers[1].Damage, Is.EqualTo(100));
            Assert.That(feed.Numbers[1].Critical, Is.True);
            Assert.That(feed.Numbers[1].Killed, Is.True);
            Assert.That(feed.Numbers[1].Point, Is.Null);
        }

        [Test]
        public void AHitWithoutDamageShowsNothing()
        {
            var feed = new DamageNumberFeed(_settings);

            Assert.That(feed.Add(new HitConfirm(0, HitZone.Head, false, false)), Is.EqualTo(0));
            Assert.That(feed.Numbers.Count, Is.EqualTo(0));
        }

        [Test]
        public void AddingToNoFeedIsRejected()
        {
            Assert.Throws<ArgumentNullException>(() => DamageNumberHits.Add(null, new HitConfirm(10, HitZone.Body, false, false)));
        }

        [Test]
        public void TheHitPointTakesPartInEquality()
        {
            var at = new HitConfirm(10, HitZone.Body, false, false, new Vector3(1f, 0f, 0f));
            var elsewhere = new HitConfirm(10, HitZone.Body, false, false, new Vector3(2f, 0f, 0f));
            var unknown = new HitConfirm(10, HitZone.Body, false, false);

            Assert.That(unknown.Point, Is.Null);
            Assert.That(at, Is.EqualTo(new HitConfirm(10, HitZone.Body, false, false, new Vector3(1f, 0f, 0f))));
            Assert.That(at, Is.Not.EqualTo(elsewhere));
            Assert.That(at, Is.Not.EqualTo(unknown));
        }
    }
}

using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StatusEffectHealthTests
    {
        private const string _poison = "poison";
        private const string _blind = "blind";

        private readonly List<string> _started = new List<string>();
        private readonly List<string> _ended = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _started.Clear();
            _ended.Clear();
        }

        [Test]
        public void EachTickTakesItsDamageFromTheHealth()
        {
            var health = new Health(20);
            var receiver = new StatusEffectHealth(health);
            receiver.Afflict(new StatusEffectSpec(_poison, 3f, 1f, 2), 1, "fang");

            receiver.Advance(0.5f);
            Assert.That(health.Current, Is.EqualTo(20), "the first tick comes after one interval");

            receiver.Advance(2.5f);

            Assert.That(health.Current, Is.EqualTo(14));
            Assert.That(receiver.Has(_poison), Is.False);
            Assert.That(receiver.Count, Is.Zero);
        }

        [Test]
        public void TheGameCanRouteTheDamageItself()
        {
            var health = new Health(20);
            var routed = new List<StatusEffectTick>();
            var receiver = new StatusEffectHealth(health, routed.Add);
            receiver.Afflict(new StatusEffectSpec(_poison, 2f, 1f, 3), 4, "fang");

            receiver.Advance(2f);

            Assert.That(health.Current, Is.EqualTo(20), "a routed tick is the game's to apply");
            Assert.That(routed, Has.Count.EqualTo(2));
            Assert.That(routed[0].Damage, Is.EqualTo(3));
            Assert.That(routed[0].KindId, Is.EqualTo(_poison));
            Assert.That(routed[0].SourceId, Is.EqualTo(4));
            Assert.That(routed[0].SourceItemId, Is.EqualTo("fang"));
        }

        [Test]
        public void TheTicksStopWhenTheHealthRunsOutAndTheEffectsEnd()
        {
            var health = new Health(3);
            var receiver = Watch(new StatusEffectHealth(health));
            receiver.Afflict(new StatusEffectSpec(_poison, 10f, 0.5f, 2), null, null);
            receiver.Afflict(new StatusEffectSpec(_blind, 10f, 1f, 0), null, null);
            var applied = 0;
            health.Changed += () => applied++;

            receiver.Advance(5f);

            Assert.That(health.IsDead, Is.True);
            Assert.That(applied, Is.EqualTo(2), "no tick lands after the one that killed");
            Assert.That(receiver.Count, Is.Zero);
            Assert.That(_ended, Is.EquivalentTo(new[] { _poison, _blind }));
        }

        [Test]
        public void ADeadBodyTakesNoNewEffect()
        {
            var health = new Health(1);
            health.TakeDamage(1);
            var receiver = Watch(new StatusEffectHealth(health));

            Assert.That(receiver.Afflict(new StatusEffectSpec(_poison, 3f, 1f, 1), null, null), Is.Null);
            Assert.That(receiver.Count, Is.Zero);
            Assert.That(_started, Is.Empty);
        }

        [Test]
        public void StartAndEndAreToldOncePerKind()
        {
            var receiver = Watch(new StatusEffectHealth(new Health(100)));

            receiver.Afflict(new StatusEffectSpec(_poison, 2f, 1f, 1), null, null);
            receiver.Afflict(new StatusEffectSpec(_poison, 2f, 1f, 1), null, null);
            Assert.That(_started, Is.EqualTo(new[] { _poison }), "renewing a running kind does not start it again");

            receiver.Advance(3f);
            Assert.That(_ended, Is.EqualTo(new[] { _poison }));

            receiver.Clear();
            Assert.That(_ended, Is.EqualTo(new[] { _poison }), "an ended kind is not ended again by clearing");
        }

        [Test]
        public void ClearingEndsEveryRunningKind()
        {
            var receiver = Watch(new StatusEffectHealth(new Health(100)));
            receiver.Afflict(new StatusEffectSpec(_poison, 5f, 1f, 1), null, null);
            receiver.Afflict(new StatusEffectSpec(_blind, 5f, 1f, 0), null, null);

            receiver.Clear();

            Assert.That(receiver.Count, Is.Zero);
            Assert.That(_ended, Is.EquivalentTo(new[] { _poison, _blind }));
        }

        [Test]
        public void ClearingFromTheDamageRouteDoesNotEndAKindTwice()
        {
            StatusEffectHealth receiver = null;
            var health = new Health(100);
            receiver = Watch(new StatusEffectHealth(health, tick => receiver.Clear()));
            receiver.Afflict(new StatusEffectSpec(_poison, 1f, 1f, 1), null, null);
            receiver.Afflict(new StatusEffectSpec(_blind, 5f, 1f, 0), null, null);

            receiver.Advance(1f);

            Assert.That(_ended, Is.EquivalentTo(new[] { _poison, _blind }));
        }

        [Test]
        public void AdvancingFromTheDamageRouteIsRefused()
        {
            StatusEffectHealth receiver = null;
            var reenter = true;
            receiver = new StatusEffectHealth(new Health(100), tick =>
            {
                if (reenter)
                {
                    receiver.Advance(0f);
                }
            });
            receiver.Afflict(new StatusEffectSpec(_poison, 5f, 1f, 1), null, null);

            Assert.Throws<InvalidOperationException>(() => receiver.Advance(1f));

            reenter = false;
            Assert.DoesNotThrow(() => receiver.Advance(1f), "the guard is lifted after a refusal");
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => new StatusEffectHealth(null));
            var receiver = new StatusEffectHealth(new Health(1));
            Assert.Throws<ArgumentNullException>(() => receiver.Afflict(null, null, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => receiver.Advance(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => receiver.Advance(float.NaN));
        }

        private StatusEffectHealth Watch(StatusEffectHealth receiver)
        {
            receiver.Started += _started.Add;
            receiver.Ended += _ended.Add;
            return receiver;
        }
    }
}

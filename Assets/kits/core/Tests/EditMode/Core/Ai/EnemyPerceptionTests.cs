using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class EnemyPerceptionTests
    {
        private static readonly Vector3 _self = new Vector3(1f, 0f, 2f);
        private static readonly Vector3 _target = new Vector3(4f, 0f, 6f);

        [Test]
        public void ShortFormIsUnhurtAndUnsuppressed()
        {
            var perception = new EnemyPerception(_self, _target, true, false, null);

            Assert.That(perception.Self, Is.EqualTo(_self));
            Assert.That(perception.Target, Is.EqualTo(_target));
            Assert.That(perception.HasLineOfSight, Is.True);
            Assert.That(perception.HeardNoise, Is.False);
            Assert.That(perception.NoisePosition, Is.Null);
            Assert.That(perception.WasHit, Is.False);
            Assert.That(perception.HitSource, Is.Null);
            Assert.That(perception.HealthFraction, Is.EqualTo(1f));
            Assert.That(perception.IsSuppressed, Is.False);
            Assert.That(perception.SuppressionLevel, Is.Zero);
        }

        [Test]
        public void AwarenessFollowsSightWhenNotGiven()
        {
            var seen = new EnemyPerception(_self, _target, true, false, null, false, null, 1f);
            var unseen = new EnemyPerception(_self, _target, false, false, null, false, null, 1f);

            Assert.That(seen.Awareness, Is.EqualTo(EnemyPerception.FullAwareness));
            Assert.That(unseen.Awareness, Is.Zero);
            Assert.That(EnemyPerception.AwarenessFromSight(true), Is.EqualTo(1f));
            Assert.That(EnemyPerception.AwarenessFromSight(false), Is.Zero);
        }

        [Test]
        public void SuppressionLevelSitsAtTheEndsWhenNotGiven()
        {
            var suppressed = new EnemyPerception(_self, null, false, false, null, false, null, 1f, 0f, true);
            var calm = new EnemyPerception(_self, null, false, false, null, false, null, 1f, 0f, false);

            Assert.That(suppressed.SuppressionLevel, Is.EqualTo(1f));
            Assert.That(calm.SuppressionLevel, Is.Zero);
        }

        [Test]
        public void WithSuppressionKeepsEverythingElse()
        {
            var noise = new Vector3(0f, 0f, -3f);
            var hit = new Vector3(9f, 1f, 9f);
            var perception = new EnemyPerception(_self, _target, true, true, noise, true, hit, 0.4f, 0.6f, false, 0f);

            var changed = perception.WithSuppression(0.25f, true);

            Assert.That(changed.IsSuppressed, Is.True);
            Assert.That(changed.SuppressionLevel, Is.EqualTo(0.25f));
            Assert.That(changed.Self, Is.EqualTo(_self));
            Assert.That(changed.Target, Is.EqualTo(_target));
            Assert.That(changed.HasLineOfSight, Is.True);
            Assert.That(changed.HeardNoise, Is.True);
            Assert.That(changed.NoisePosition, Is.EqualTo(noise));
            Assert.That(changed.WasHit, Is.True);
            Assert.That(changed.HitSource, Is.EqualTo(hit));
            Assert.That(changed.HealthFraction, Is.EqualTo(0.4f));
            Assert.That(changed.Awareness, Is.EqualTo(0.6f));
        }

        [TestCase(-0.1f)]
        [TestCase(1.1f)]
        [TestCase(float.NaN)]
        public void RejectsHealthOutsideZeroToOne(float health)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new EnemyPerception(_self, null, false, false, null, false, null, health));
        }

        [TestCase(-0.1f)]
        [TestCase(1.1f)]
        [TestCase(float.NaN)]
        public void RejectsAwarenessOutsideZeroToOne(float awareness)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => _ = new EnemyPerception(_self, null, false, false, null, false, null, 1f, awareness, false));
        }

        [TestCase(-0.1f)]
        [TestCase(1.1f)]
        [TestCase(float.NaN)]
        public void RejectsSuppressionOutsideZeroToOne(float level)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => _ = new EnemyPerception(_self, null, false, false, null, false, null, 1f, 0f, true, level));
        }

        [Test]
        public void ContributorsChainOnTheCopy()
        {
            var noise = new Vector3(-5f, 0f, 0f);
            IPerceptionContributor[] chain = { new BlindContributor(), new NoiseContributor(noise) };
            var perception = new EnemyPerception(_self, _target, true, false, null, true, _target, 0.5f);

            var contributed = perception;
            foreach (var contributor in chain)
            {
                contributed = contributor.Contribute(contributed);
            }

            Assert.That(contributed.Target, Is.Null);
            Assert.That(contributed.HasLineOfSight, Is.False);
            Assert.That(contributed.Awareness, Is.Zero);
            Assert.That(contributed.HeardNoise, Is.True);
            Assert.That(contributed.NoisePosition, Is.EqualTo(noise));
            Assert.That(contributed.WasHit, Is.True);
            Assert.That(contributed.HealthFraction, Is.EqualTo(0.5f));
            Assert.That(perception.Target, Is.EqualTo(_target), "the original perception is left alone");
        }

        // 名前でなく数で比べるのは、後ろに足す決まり (TakeCover) を崩す並べ替えを見つけるため。
        [TestCase(EnemyState.Idle, 0)]
        [TestCase(EnemyState.Patrol, 1)]
        [TestCase(EnemyState.Chase, 2)]
        [TestCase(EnemyState.Attack, 3)]
        [TestCase(EnemyState.Search, 4)]
        [TestCase(EnemyState.Dead, 5)]
        [TestCase(EnemyState.TakeCover, 6)]
        public void EnemyStateKeepsItsValue(EnemyState state, int expected)
        {
            Assert.That((int)state, Is.EqualTo(expected));
        }

        [TestCase(AwarenessStage.Unaware, 0)]
        [TestCase(AwarenessStage.Noticed, 1)]
        [TestCase(AwarenessStage.Alerted, 2)]
        [TestCase(AwarenessStage.Engaged, 3)]
        public void AwarenessStageKeepsItsValue(AwarenessStage stage, int expected)
        {
            Assert.That((int)stage, Is.EqualTo(expected));
        }

        private sealed class BlindContributor : IPerceptionContributor
        {
            public EnemyPerception Contribute(EnemyPerception perception)
            {
                return new EnemyPerception(
                    perception.Self,
                    null,
                    false,
                    perception.HeardNoise,
                    perception.NoisePosition,
                    perception.WasHit,
                    perception.HitSource,
                    perception.HealthFraction,
                    0f,
                    perception.IsSuppressed,
                    perception.SuppressionLevel);
            }
        }

        private sealed class NoiseContributor : IPerceptionContributor
        {
            private readonly Vector3 _at;

            public NoiseContributor(Vector3 at)
            {
                _at = at;
            }

            public EnemyPerception Contribute(EnemyPerception perception)
            {
                return new EnemyPerception(
                    perception.Self,
                    perception.Target,
                    perception.HasLineOfSight,
                    true,
                    _at,
                    perception.WasHit,
                    perception.HitSource,
                    perception.HealthFraction,
                    perception.Awareness,
                    perception.IsSuppressed,
                    perception.SuppressionLevel);
            }
        }
    }
}

using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class ShotPatternSpecTests
    {
        private static readonly string[] _expectedKindNames = { "straight", "homing", "arc", "placed", "pod" };

        [Test]
        public void LeftOutValuesUseTheDefaults()
        {
            var spec = new ShotPatternSpec(ShotKind.Straight);

            Assert.That(spec.Count, Is.EqualTo(1));
            Assert.That(spec.Spread, Is.EqualTo(0f));
            Assert.That(spec.Speed, Is.EqualTo(30f));
            Assert.That(spec.TurnRate, Is.EqualTo(0f));
            Assert.That(spec.TurnsInstantly, Is.False);
            Assert.That(spec.Gravity, Is.EqualTo(0f));
            Assert.That(spec.Delay, Is.EqualTo(0f));
            Assert.That(spec.Lifetime, Is.EqualTo(2f));
            Assert.That(spec.Damage, Is.EqualTo(20));
            Assert.That(spec.DownPower, Is.EqualTo(10f));
            Assert.That(spec.Cooldown, Is.EqualTo(1f));
            Assert.That(spec.Radius, Is.EqualTo(0.3f));
            Assert.That(spec.BurstRadius, Is.EqualTo(2f));
        }

        [Test]
        public void AnInfiniteTurnRateIsAllowed()
        {
            var homing = new ShotPatternSpec(ShotKind.Homing, turnRate: float.PositiveInfinity);
            var pod = new ShotPatternSpec(ShotKind.Pod, turnRate: float.PositiveInfinity);

            Assert.That(homing.TurnsInstantly, Is.True);
            Assert.That(float.IsPositiveInfinity(homing.TurnRate), Is.True);
            Assert.That(pod.TurnsInstantly, Is.True);
            Assert.That(new ShotPatternSpec(ShotKind.Homing, turnRate: 90f).TurnsInstantly, Is.False);
        }

        [Test]
        public void BadValuesAreRefusedByTheirName()
        {
            Assert.That(ParamOf(() => new ShotPatternSpec((ShotKind)99)), Is.EqualTo("kind"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Straight, count: 0)), Is.EqualTo("count"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Straight, spread: 361f)), Is.EqualTo("spread"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Straight, spread: float.NaN)), Is.EqualTo("spread"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Straight, turnRate: -1f)), Is.EqualTo("turnRate"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Straight, turnRate: float.NaN)), Is.EqualTo("turnRate"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Homing, turnRate: float.NegativeInfinity)), Is.EqualTo("turnRate"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Straight, speed: float.PositiveInfinity)), Is.EqualTo("speed"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Straight, lifetime: 0f)), Is.EqualTo("lifetime"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Straight, damage: -1)), Is.EqualTo("damage"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Straight, radius: 0f)), Is.EqualTo("radius"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Straight, burstRadius: 0f)), Is.EqualTo("burstRadius"));
        }

        [Test]
        public void AKindIsRefusedWithoutTheValueThatMakesItFlyThatWay()
        {
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Homing)), Is.EqualTo("turnRate"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Arc)), Is.EqualTo("gravity"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Straight, speed: 0f)), Is.EqualTo("speed"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Homing, speed: 0f, turnRate: 90f)), Is.EqualTo("speed"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Arc, speed: 0f, gravity: 9f)), Is.EqualTo("speed"));

            Assert.DoesNotThrow(() => _ = new ShotPatternSpec(ShotKind.Placed, speed: 0f));
            Assert.DoesNotThrow(() => _ = new ShotPatternSpec(ShotKind.Pod, speed: 0f));
        }

        [Test]
        public void KindsHaveLowercaseNamesBothWays()
        {
            Assert.That(ShotKinds.Names, Is.EqualTo(_expectedKindNames));
            foreach (var kind in ShotKinds.All)
            {
                Assert.That(ShotKinds.FromName(ShotKinds.NameOf(kind)), Is.EqualTo(kind));
            }

            Assert.Throws<ArgumentOutOfRangeException>(() => ShotKinds.FromName("Homing"));
            Assert.Throws<ArgumentOutOfRangeException>(() => ShotKinds.NameOf((ShotKind)99));
        }

        [Test]
        public void OnlyHomingAndPodSteer()
        {
            Assert.That(ShotKinds.Steers(ShotKind.Homing), Is.True);
            Assert.That(ShotKinds.Steers(ShotKind.Pod), Is.True);
            Assert.That(ShotKinds.Steers(ShotKind.Straight), Is.False);
            Assert.That(ShotKinds.Steers(ShotKind.Arc), Is.False);
            Assert.That(ShotKinds.Steers(ShotKind.Placed), Is.False);
        }

        [Test]
        public void TheStageAndFiringValuesDefaultToAPlainSingleShot()
        {
            var spec = new ShotPatternSpec(ShotKind.Straight);

            Assert.That(spec.VerticalTurnRate, Is.Null);
            Assert.That(spec.Burst, Is.EqualTo(1));
            Assert.That(spec.BurstInterval, Is.EqualTo(0f));
            Assert.That(spec.Yaw, Is.EqualTo(0f));
            Assert.That(spec.Pitch, Is.EqualTo(0f));
            Assert.That(spec.Linger, Is.EqualTo(0f));
            Assert.That(spec.Stun, Is.EqualTo(0f));
            Assert.That(spec.Knock, Is.EqualTo(0f));
            Assert.That(spec.Then, Is.Null);
        }

        [Test]
        public void BadStageAndFiringValuesAreRefusedByTheirName()
        {
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Homing, turnRate: 90f, verticalTurnRate: -1f)), Is.EqualTo("verticalTurnRate"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Straight, burst: 0)), Is.EqualTo("burst"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Straight, burstInterval: -0.1f)), Is.EqualTo("burstInterval"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Straight, yaw: 181f)), Is.EqualTo("yaw"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Straight, pitch: -91f)), Is.EqualTo("pitch"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Straight, linger: -1f)), Is.EqualTo("linger"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Straight, stun: float.NaN)), Is.EqualTo("stun"));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Straight, knock: float.PositiveInfinity)), Is.EqualTo("knock"));
        }

        [Test]
        public void AHomingShotMayTurnOnlyUpAndDown()
        {
            var spec = new ShotPatternSpec(ShotKind.Homing, verticalTurnRate: 60f);

            Assert.That(spec.TurnRate, Is.EqualTo(0f));
            Assert.That(spec.VerticalTurnRate, Is.EqualTo(60f));
            Assert.That(ParamOf(() => new ShotPatternSpec(ShotKind.Homing, verticalTurnRate: 0f)), Is.EqualTo("turnRate"));
        }

        [Test]
        public void OnlyAShotThatDoesNotBurstGoesOnToANextStage()
        {
            var next = new ShotPatternSpec(ShotKind.Straight);

            Assert.DoesNotThrow(() => _ = new ShotPatternSpec(ShotKind.Straight, then: next));
            Assert.DoesNotThrow(() => _ = new ShotPatternSpec(ShotKind.Homing, turnRate: 90f, then: next));
            Assert.That(Assert.Throws<ArgumentException>(() => _ = new ShotPatternSpec(ShotKind.Arc, gravity: 9f, then: next)).ParamName, Is.EqualTo("then"));
            Assert.That(Assert.Throws<ArgumentException>(() => _ = new ShotPatternSpec(ShotKind.Pod, then: next)).ParamName, Is.EqualTo("then"));
            Assert.That(Assert.Throws<ArgumentException>(() => _ = new ShotPatternSpec(ShotKind.Placed, then: next)).ParamName, Is.EqualTo("then"));
        }

        [Test]
        public void WithLifetimeKeepsEverythingElse()
        {
            var next = new ShotPatternSpec(ShotKind.Straight);
            var spec = new ShotPatternSpec(
                ShotKind.Homing, count: 2, spread: 10f, speed: 5f, turnRate: 30f, lifetime: 3f, damage: 7, verticalTurnRate: 15f, burst: 3, burstInterval: 0.1f,
                yaw: 20f, pitch: 10f, linger: 0.5f, stun: 0.2f, knock: -4f, then: next);

            var copy = spec.WithLifetime(1.25f);

            Assert.That(copy.Lifetime, Is.EqualTo(1.25f));
            Assert.That(copy.Kind, Is.EqualTo(ShotKind.Homing));
            Assert.That(copy.Count, Is.EqualTo(2));
            Assert.That(copy.Damage, Is.EqualTo(7));
            Assert.That(copy.VerticalTurnRate, Is.EqualTo(15f));
            Assert.That(copy.Burst, Is.EqualTo(3));
            Assert.That(copy.Yaw, Is.EqualTo(20f));
            Assert.That(copy.Pitch, Is.EqualTo(10f));
            Assert.That(copy.Linger, Is.EqualTo(0.5f));
            Assert.That(copy.Stun, Is.EqualTo(0.2f));
            Assert.That(copy.Knock, Is.EqualTo(-4f));
            Assert.That(copy.Then, Is.SameAs(next));
        }

        private static string ParamOf(Func<ShotPatternSpec> create)
        {
            return Assert.Throws<ArgumentOutOfRangeException>(() => create()).ParamName;
        }
    }
}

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

        private static string ParamOf(Func<ShotPatternSpec> create)
        {
            return Assert.Throws<ArgumentOutOfRangeException>(() => create()).ParamName;
        }
    }
}

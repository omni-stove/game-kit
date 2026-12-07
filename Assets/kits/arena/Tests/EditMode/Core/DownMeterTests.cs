using GameKit.Core;
using NUnit.Framework;

namespace Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class DownMeterTests
    {
        [Test]
        public void TheSpecHandsItsDownValuesToTheCoreMeter()
        {
            var spec = new Spec(downMax: 80f, downDecayPerSecond: 10f, downedSeconds: 2f, getUpInvulnerableSeconds: 0.5f);

            Assert.That(spec.Down.DownMax, Is.EqualTo(80f));
            Assert.That(spec.Down.DecayPerSecond, Is.EqualTo(10f));
            Assert.That(spec.Down.DownedSeconds, Is.EqualTo(2f));
            Assert.That(spec.Down.GetUpInvulnerableSeconds, Is.EqualTo(0.5f));
        }

        [Test]
        public void TheDefaultSpecUsesTheCoreDefaults()
        {
            var down = Spec.Default.Down;

            Assert.That(down.DownMax, Is.EqualTo(DownMeterSpec.DefaultDownMax));
            Assert.That(down.DecayPerSecond, Is.EqualTo(DownMeterSpec.DefaultDecayPerSecond));
            Assert.That(down.DownedSeconds, Is.EqualTo(DownMeterSpec.DefaultDownedSeconds));
            Assert.That(down.GetUpInvulnerableSeconds, Is.EqualTo(DownMeterSpec.DefaultGetUpInvulnerableSeconds));
        }

        [Test]
        public void AttacksInARowKnockDownAndTheGetUpIsInvulnerable()
        {
            var spec = new Spec(downMax: 100f, downDecayPerSecond: 20f, downedSeconds: 2f, getUpInvulnerableSeconds: 1f);
            var meter = new DownMeter(spec.Down, 1f);

            Assert.That(meter.Hit(60f), Is.EqualTo(DownHit.Taken));
            Assert.That(meter.Hit(40f), Is.EqualTo(DownHit.KnockedDown));

            meter.Tick(2f);

            Assert.That(meter.IsInvulnerable, Is.True);
            Assert.That(meter.Hit(500f), Is.EqualTo(DownHit.Missed));
        }

        [Test]
        public void TheResistanceComesFromComposedStats()
        {
            var shot = new ShotPatternSpec(ShotKind.Straight);
            var stats = new RobotStats(new BodyStats(downResistance: 4f), shot, shot, shot);
            var meter = new DownMeter(new Spec(downMax: 100f).Down, stats.DownResistance);

            meter.Hit(100f);

            Assert.That(meter.Value, Is.EqualTo(25f));
        }
    }
}

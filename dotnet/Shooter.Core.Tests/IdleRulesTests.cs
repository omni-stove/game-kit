using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // IdleTracker は GameKit.Core に移ったので、ここでは shooter の GameRules の秒数がそのまま渡ることだけを見る。
    public sealed class IdleRulesTests
    {
        [Test]
        public void TheWarningSecondsComeFromTheRules()
        {
            var rules = GameRules.Default.WithIdleKickSeconds(120f).WithIdleWarningSeconds(30f);

            var tracker = new IdleTracker(rules.IdleKickSeconds, rules.IdleWarningSeconds);
            tracker.Add(1);

            Assert.That(tracker.WarningSeconds, Is.EqualTo(30f));
            Assert.That(tracker.Advance(1, 89f), Is.EqualTo(IdleChange.None));
            Assert.That(tracker.Advance(1, 1f), Is.EqualTo(IdleChange.Warned));
            Assert.That(tracker.GetRemaining(1), Is.EqualTo(30f));
        }

        [Test]
        public void TheDefaultRulesWarnFifteenSecondsBefore()
        {
            var rules = GameRules.Default.WithIdleKickSeconds(120f);

            Assert.That(new IdleTracker(rules.IdleKickSeconds, rules.IdleWarningSeconds).WarningSeconds, Is.EqualTo(15f));
        }
    }
}

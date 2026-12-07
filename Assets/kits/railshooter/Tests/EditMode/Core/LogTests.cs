using GameKit.Core;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    public sealed class LogTests
    {
        [Test]
        public void TheSourceLinesStartWithTheRailShooterTagAndFallBackToTheDefaults()
        {
            Assert.That(Log.Tag, Is.EqualTo("[RailShooter]"));
            Assert.That(
                ContentLog.SourceMissing(Log.Tag, "RailShooter/rules"),
                Is.EqualTo("[RailShooter] no 'RailShooter/rules' was found; using the built-in defaults"));
            Assert.That(ContentLog.SourceRejected(Log.Tag, "rules: broken"), Is.EqualTo("[RailShooter] rules: broken; using the built-in defaults"));
            Assert.That(
                ContentLog.ContentRejected(Log.Tag, "no path"),
                Is.EqualTo("[RailShooter] the JSON files do not fit together (no path); using the built-in defaults for all of them"));
        }

        [Test]
        public void TheGameLinesNameWhatHappened()
        {
            Assert.That(Log.EnemySpawned("fighter", 100f), Is.EqualTo("[RailShooter] 'fighter' appeared at 100"));
            Assert.That(Log.EnemyDestroyed("fighter", 100), Is.EqualTo("[RailShooter] 'fighter' shot down for 100 points"));
            Assert.That(Log.ChainDestroyed(3, 200), Is.EqualTo("[RailShooter] lock-on shot down 3 enemies at once for 200 bonus points"));
            Assert.That(Log.RingPassed(3, 9), Is.EqualTo("[RailShooter] ring passed; healed 3 to 9"));
            Assert.That(Log.BossAppeared("warden"), Is.EqualTo("[RailShooter] boss 'warden' appeared"));
            Assert.That(Log.BossPartDestroyed("warden", "core", 1), Is.EqualTo("[RailShooter] boss 'warden' lost part 'core'; 1 part left"));
            Assert.That(Log.Ended(Outcome.Won, 61.5f, 2300, 0.75f), Is.EqualTo("[RailShooter] Won in 61.50s with 2300 points and 75% of shots hit"));
        }
    }
}

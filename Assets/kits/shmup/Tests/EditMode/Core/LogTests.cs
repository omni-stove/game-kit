using System.Globalization;
using System.Threading;
using GameKit.Core;
using NUnit.Framework;

namespace Shmup.Core.Tests
{
    public sealed class LogTests
    {
        [Test]
        public void EveryLineStartsWithTheShmupTag()
        {
            var lines = new[]
            {
                ContentLog.SourceMissing(Log.Tag, "Shmup/tuning"),
                ContentLog.SourceRejected(Log.Tag, "tuning: broken"),
                ContentLog.ContentRejected(Log.Tag, "enemy 'x' is missing"),
                Log.Started(8, "core"),
                Log.BulletsDropped(3, 2048),
                Log.PlayerHit(2),
                Log.Bombed(1),
                Log.EnemyKilled("drone", 100),
                Log.BossAppeared("core"),
                Log.PhaseChanged("core", 1, 3, false),
                Log.BossEscaped("core"),
                Log.Ended(Outcome.Won, 1.5, 0),
            };

            foreach (var line in lines)
            {
                Assert.That(line, Does.StartWith("[Shmup] "));
            }
        }

        [Test]
        public void TheSourceLinesNameTheSourceAndFallBackToTheDefaults()
        {
            Assert.That(ContentLog.SourceMissing(Log.Tag, "Shmup/tuning"), Is.EqualTo("[Shmup] no 'Shmup/tuning' was found; using the built-in defaults"));
            Assert.That(ContentLog.SourceRejected(Log.Tag, "tuning: broken"), Is.EqualTo("[Shmup] tuning: broken; using the built-in defaults"));
            Assert.That(
                ContentLog.ContentRejected(Log.Tag, "enemy 'x' is missing"),
                Is.EqualTo("[Shmup] the JSON files do not fit together (enemy 'x' is missing); using the built-in defaults for all of them"));
        }

        [Test]
        public void TheEventLinesNameWhatHappened()
        {
            Assert.That(Log.PlayerHit(2), Is.EqualTo("[Shmup] hit; 2 lives left"));
            Assert.That(Log.PlayerHit(1), Is.EqualTo("[Shmup] hit; 1 life left"));
            Assert.That(Log.Bombed(0), Is.EqualTo("[Shmup] bomb; 0 bombs left"));
            Assert.That(Log.Bombed(1), Is.EqualTo("[Shmup] bomb; 1 bomb left"));
            Assert.That(Log.EnemyKilled("drone", 100), Is.EqualTo("[Shmup] 'drone' killed for 100 points"));
            Assert.That(Log.BossAppeared("core"), Is.EqualTo("[Shmup] boss 'core' appeared"));
            Assert.That(Log.PhaseChanged("core", 1, 3, false), Is.EqualTo("[Shmup] 'core' phase 2/3 after the last one was broken"));
            Assert.That(Log.PhaseChanged("core", 2, 3, true), Is.EqualTo("[Shmup] 'core' phase 3/3 after the time ran out"));
            Assert.That(Log.BossEscaped("core"), Is.EqualTo("[Shmup] boss 'core' escaped when its last phase ran out of time"));
        }

        [Test]
        public void TheStartLineCountsTheEnemiesBeforeTheBoss()
        {
            Assert.That(Log.Started(8, "core"), Is.EqualTo("[Shmup] started; 8 enemies before boss 'core'"));
            Assert.That(Log.Started(1, "core"), Is.EqualTo("[Shmup] started; 1 enemy before boss 'core'"));
        }

        [Test]
        public void TheDroppedLineCountsTheBulletsAndNamesTheItemToRaise()
        {
            Assert.That(
                Log.BulletsDropped(3, 2048),
                Is.EqualTo("[Shmup] 3 bullets were not fired because the enemy bullets were at their capacity of 2048; raise enemyBulletCapacity in tuning.json"));
            Assert.That(
                Log.BulletsDropped(1, 1),
                Is.EqualTo("[Shmup] 1 bullet was not fired because the enemy bullets were at their capacity of 1; raise enemyBulletCapacity in tuning.json"));
        }

        [Test]
        public void TheEndLineNamesTheOutcomeTheTimeAndTheScore()
        {
            Assert.That(Log.Ended(Outcome.Won, 83.25, 12340), Is.EqualTo("[Shmup] Won in 83.25s with 12340 points"));
            Assert.That(Log.Ended(Outcome.Lost, 2, 0), Is.EqualTo("[Shmup] Lost in 2.00s with 0 points"));
        }

        [Test]
        public void TheEndLineIsTheSameInEveryCulture()
        {
            var previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");

                Assert.That(Log.Ended(Outcome.Won, 1.5, 1000), Is.EqualTo("[Shmup] Won in 1.50s with 1000 points"));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }
    }
}

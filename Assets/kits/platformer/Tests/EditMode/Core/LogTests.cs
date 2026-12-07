using System.Globalization;
using System.Threading;
using GameKit.Core;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    public sealed class LogTests
    {
        [Test]
        public void EveryLineStartsWithThePlatformerTag()
        {
            var lines = new[]
            {
                Log.Ended(Outcome.Won, 1.5),
                Log.RoomEntered("pit", "west"),
                Log.AbilityGained("dash", "dash-orb"),
                Log.Saved("pit", "pit-save"),
                Log.SaveFailed("disk full"),
                Log.SaveRejected("broken"),
                Log.Continued("pit", "pit-save"),
                Log.StartedOver("entry"),
                Log.Hurt("walker", 1, 4),
                Log.Fell("pit"),
                Log.EnemyKilled("pit", "walker", 0),
                Log.NoInputActions("Resources/Platformer/input.json"),
                Log.InputActionsRejected("input", "broken"),
            };

            foreach (var line in lines)
            {
                Assert.That(line, Does.StartWith("[Platformer] "));
            }
        }

        [Test]
        public void TheSourceLinesNameTheSourceAndFallBackToTheDefaults()
        {
            Assert.That(Log.Tag, Is.EqualTo("[Platformer]"));
            Assert.That(
                ContentLog.SourceMissing(Log.Tag, "Platformer/tuning"), Is.EqualTo("[Platformer] no 'Platformer/tuning' was found; using the built-in defaults"));
            Assert.That(ContentLog.SourceRejected(Log.Tag, "tuning: broken"), Is.EqualTo("[Platformer] tuning: broken; using the built-in defaults"));
            Assert.That(
                ContentLog.ContentRejected(Log.Tag, "broken"),
                Is.EqualTo("[Platformer] the JSON files do not fit together (broken); using the built-in defaults for all of them"));
        }

        [Test]
        public void TheEndLineNamesTheOutcomeAndTheTime()
        {
            Assert.That(Log.Ended(Outcome.Won, 83.25), Is.EqualTo("[Platformer] Won in 83.25s"));
            Assert.That(Log.Ended(Outcome.Lost, 2), Is.EqualTo("[Platformer] Lost in 2.00s"));
        }

        [Test]
        public void TheEventLinesNameWhatHappenedById()
        {
            Assert.That(Log.RoomEntered("pit", "west"), Is.EqualTo("[Platformer] entered room 'pit' through exit 'west'"));
            Assert.That(Log.RoomEntered("entry", null), Is.EqualTo("[Platformer] entered room 'entry'"));
            Assert.That(Log.AbilityGained("dash", "dash-orb"), Is.EqualTo("[Platformer] gained ability 'dash' from pickup 'dash-orb'"));
            Assert.That(Log.Saved("pit", "pit-save"), Is.EqualTo("[Platformer] saved at 'pit-save' in room 'pit'"));
            Assert.That(Log.Continued("pit", "pit-save"), Is.EqualTo("[Platformer] continued from 'pit-save' in room 'pit'"));
            Assert.That(Log.Hurt("walker", 1, 4), Is.EqualTo("[Platformer] hurt by 'walker' for 1 (4 left)"));
            Assert.That(Log.Fell("pit"), Is.EqualTo("[Platformer] fell out of room 'pit'"));
            Assert.That(Log.EnemyKilled("pit", "chaser", 1), Is.EqualTo("[Platformer] defeated 'chaser' #1 in room 'pit'"));
        }

        [Test]
        public void TheInputLinesNameWhereTheActionsWereLookedFor()
        {
            Assert.That(
                Log.NoInputActions("Resources/Platformer/input.json"),
                Is.EqualTo("[Platformer] no input actions at Resources/Platformer/input.json; the game cannot be played"));
            Assert.That(Log.InputActionsRejected("custom-input", "no map"), Is.EqualTo("[Platformer] the input actions 'custom-input' could not be used: no map"));
        }

        [Test]
        public void TheEndLineIsTheSameInEveryCulture()
        {
            var previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");

                Assert.That(Log.Ended(Outcome.Won, 1.5), Is.EqualTo("[Platformer] Won in 1.50s"));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }
    }
}

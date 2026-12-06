using System.Globalization;
using System.Threading;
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
                Log.SourceMissing("Platformer/tuning"),
                Log.SourceRejected("tuning: broken"),
                Log.Ended(Outcome.Won, 1.5),
            };

            foreach (var line in lines)
            {
                Assert.That(line, Does.StartWith("[Platformer] "));
            }
        }

        [Test]
        public void TheSourceLinesNameTheSourceAndFallBackToTheDefaults()
        {
            Assert.That(Log.SourceMissing("Platformer/tuning"), Is.EqualTo("[Platformer] no 'Platformer/tuning' was found; using the built-in defaults"));
            Assert.That(Log.SourceRejected("tuning: broken"), Is.EqualTo("[Platformer] tuning: broken; using the built-in defaults"));
        }

        [Test]
        public void TheEndLineNamesTheOutcomeAndTheTime()
        {
            Assert.That(Log.Ended(Outcome.Won, 83.25), Is.EqualTo("[Platformer] Won in 83.25s"));
            Assert.That(Log.Ended(Outcome.Lost, 2), Is.EqualTo("[Platformer] Lost in 2.00s"));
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

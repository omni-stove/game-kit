using System.Globalization;
using System.Threading;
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
                Log.SourceMissing("Shmup/tuning"),
                Log.SourceRejected("tuning: broken"),
                Log.Ended(Outcome.Won, 1.5),
            };

            foreach (var line in lines)
            {
                Assert.That(line, Does.StartWith("[Shmup] "));
            }
        }

        [Test]
        public void TheSourceLinesNameTheSourceAndFallBackToTheDefaults()
        {
            Assert.That(Log.SourceMissing("Shmup/tuning"), Is.EqualTo("[Shmup] no 'Shmup/tuning' was found; using the built-in defaults"));
            Assert.That(Log.SourceRejected("tuning: broken"), Is.EqualTo("[Shmup] tuning: broken; using the built-in defaults"));
        }

        [Test]
        public void TheEndLineNamesTheOutcomeAndTheTime()
        {
            Assert.That(Log.Ended(Outcome.Won, 83.25), Is.EqualTo("[Shmup] Won in 83.25s"));
            Assert.That(Log.Ended(Outcome.Lost, 2), Is.EqualTo("[Shmup] Lost in 2.00s"));
        }

        [Test]
        public void TheEndLineIsTheSameInEveryCulture()
        {
            var previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");

                Assert.That(Log.Ended(Outcome.Won, 1.5), Is.EqualTo("[Shmup] Won in 1.50s"));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }
    }
}

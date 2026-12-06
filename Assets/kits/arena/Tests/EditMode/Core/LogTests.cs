using NUnit.Framework;

namespace Arena.Core.Tests
{
    public sealed class LogTests
    {
        [Test]
        public void TheSourceLinesStartWithTheArenaTagAndFallBackToTheDefaults()
        {
            Assert.That(Log.Tag, Is.EqualTo("[Arena]"));
            Assert.That(Log.SourceMissing("Arena/parts"), Is.EqualTo("[Arena] no 'Arena/parts' was found; using the built-in defaults"));
            Assert.That(Log.SourceRejected("parts: broken"), Is.EqualTo("[Arena] parts: broken; using the built-in defaults"));
        }

        [Test]
        public void AFailedSaveNamesTheSlotAndKeepsTheLoadout()
        {
            Assert.That(
                Log.SaveFailed("arena-parts", "disk full"),
                Is.EqualTo("[Arena] the owned parts could not be saved to 'arena-parts': disk full; the loadout is kept until the game ends"));
        }
    }
}

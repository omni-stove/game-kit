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
            Assert.That(
                Log.ContentRejected("no robot"),
                Is.EqualTo("[Arena] the JSON files do not fit together (no robot); using the built-in defaults for all of them"));
        }
    }
}

using GameKit.Core;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class LogTests
    {
        [Test]
        public void TheSourceLinesStartWithTheRtsTagAndFallBackToTheDefaults()
        {
            Assert.That(Log.Tag, Is.EqualTo("[Rts]"));
            Assert.That(ContentLog.SourceMissing(Log.Tag, "Rts/rules"), Is.EqualTo("[Rts] no 'Rts/rules' was found; using the built-in defaults"));
            Assert.That(ContentLog.SourceRejected(Log.Tag, "rules: broken"), Is.EqualTo("[Rts] rules: broken; using the built-in defaults"));
            Assert.That(
                ContentLog.ContentRejected(Log.Tag, "map 'a' starts[0].factionId: 'green' is not in the factions"),
                Is.EqualTo("[Rts] the JSON files do not fit together (map 'a' starts[0].factionId: 'green' is not in the factions); using the built-in defaults for all of them"));
        }

        [Test]
        public void TheMatchLinesNameTheTickAndTheFaction()
        {
            Assert.That(Log.FactionDefeated(42, "red"), Is.EqualTo("[Rts] tick 42 faction 'red' was defeated"));
            Assert.That(Log.Ended(42, "blue"), Is.EqualTo("[Rts] tick 42 faction 'blue' won"));
            Assert.That(Log.Ended(42, null), Is.EqualTo("[Rts] tick 42 the match ended in a draw"));
        }
    }
}

using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class LogTests
    {
        [Test]
        public void TheSourceLinesStartWithTheRtsTagAndFallBackToTheDefaults()
        {
            Assert.That(Log.Tag, Is.EqualTo("[Rts]"));
            Assert.That(Log.SourceMissing("Rts/rules"), Is.EqualTo("[Rts] no 'Rts/rules' was found; using the built-in defaults"));
            Assert.That(Log.SourceRejected("rules: broken"), Is.EqualTo("[Rts] rules: broken; using the built-in defaults"));
        }
    }
}

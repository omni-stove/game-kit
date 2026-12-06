using NUnit.Framework;

namespace Brawler.Core.Tests
{
    public sealed class LogTests
    {
        [Test]
        public void TheSourceLinesStartWithTheBrawlerTagAndFallBackToTheDefaults()
        {
            Assert.That(Log.Tag, Is.EqualTo("[Brawler]"));
            Assert.That(Log.SourceMissing("Brawler/rules"), Is.EqualTo("[Brawler] no 'Brawler/rules' was found; using the built-in defaults"));
            Assert.That(Log.SourceRejected("rules: broken"), Is.EqualTo("[Brawler] rules: broken; using the built-in defaults"));
        }
    }
}

using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    public sealed class LogTests
    {
        [Test]
        public void TheSourceLinesStartWithTheRailShooterTagAndFallBackToTheDefaults()
        {
            Assert.That(Log.Tag, Is.EqualTo("[RailShooter]"));
            Assert.That(Log.SourceMissing("RailShooter/rules"), Is.EqualTo("[RailShooter] no 'RailShooter/rules' was found; using the built-in defaults"));
            Assert.That(Log.SourceRejected("rules: broken"), Is.EqualTo("[RailShooter] rules: broken; using the built-in defaults"));
        }
    }
}

using NUnit.Framework;

namespace Action3D.Core.Tests
{
    public sealed class LogTests
    {
        [Test]
        public void TheSourceLinesStartWithTheAction3DTagAndFallBackToTheDefaults()
        {
            Assert.That(Log.Tag, Is.EqualTo("[Action3D]"));
            Assert.That(Log.SourceMissing("Action3D/rules"), Is.EqualTo("[Action3D] no 'Action3D/rules' was found; using the built-in defaults"));
            Assert.That(Log.SourceRejected("rules: broken"), Is.EqualTo("[Action3D] rules: broken; using the built-in defaults"));
        }
    }
}

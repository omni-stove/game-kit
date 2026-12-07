using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class TextKeysTests
    {
        [Test]
        public void ASetKeyIsKept()
        {
            Assert.That(TextKeys.Or("game.title", "rpg.title"), Is.EqualTo("game.title"));
        }

        [Test]
        public void AnEmptyOrMissingKeyFallsBack()
        {
            Assert.That(TextKeys.Or(string.Empty, "rpg.title"), Is.EqualTo("rpg.title"));
            Assert.That(TextKeys.Or(null, "rpg.title"), Is.EqualTo("rpg.title"));
        }
    }
}

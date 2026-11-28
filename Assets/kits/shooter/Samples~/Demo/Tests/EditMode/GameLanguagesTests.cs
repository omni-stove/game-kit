using System.Linq;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    public sealed class GameLanguagesTests
    {
        private static readonly string[] _shippedNativeNames = { "日本語", "English" };

        [Test]
        public void TheShippedListKeepsJapaneseThenEnglish()
        {
            var shipped = JapaneseGameTextSetUp.LoadLanguageList();

            Assert.That(shipped.Languages, Is.EqualTo(new[] { GameLanguage.Japanese, GameLanguage.English }));
            Assert.That(shipped.Entries.Select(e => e.NativeName), Is.EqualTo(_shippedNativeNames));
            Assert.That(shipped.ForSystemLanguage("Japanese"), Is.EqualTo(GameLanguage.Japanese));
            Assert.That(shipped.ForSystemLanguage("French"), Is.EqualTo(GameLanguage.English));
        }
    }
}

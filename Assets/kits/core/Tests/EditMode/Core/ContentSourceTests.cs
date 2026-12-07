using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ContentSourceTests
    {
        [Test]
        public void TextMeansFound()
        {
            var source = new ContentSource("{}", "tuning.json");

            Assert.That(source.Found, Is.True);
            Assert.That(source.Text, Is.EqualTo("{}"));
            Assert.That(source.Name, Is.EqualTo("tuning.json"));
        }

        [Test]
        public void NullTextMeansMissing()
        {
            var source = new ContentSource(null, "Resources/Kit/tuning.json");

            Assert.That(source.Found, Is.False);
            Assert.That(source.Text, Is.Null);
            Assert.That(source.Name, Is.EqualTo("Resources/Kit/tuning.json"));
        }

        [Test]
        public void EmptyTextIsStillFound()
        {
            Assert.That(new ContentSource(string.Empty, "tuning.json").Found, Is.True);
        }

        [Test]
        public void NullNameBecomesEmpty()
        {
            Assert.That(new ContentSource("{}", null).Name, Is.EqualTo(string.Empty));
        }

        [Test]
        public void DefaultIsMissing()
        {
            Assert.That(default(ContentSource).Found, Is.False);
        }
    }
}

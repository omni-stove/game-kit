using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TypewriterTests
    {
        // 1 文字 0.1 秒、句読点の後で 0.5 秒止める。
        private static readonly TypewriterSpec _spec = new TypewriterSpec(10f, 0.5f, "、。…");

        [TestCase(0f, 1)]
        [TestCase(0.05f, 1)]
        [TestCase(0.15f, 2)]
        [TestCase(0.25f, 2)]
        [TestCase(0.65f, 2)]
        [TestCase(0.75f, 3)]
        public void TheTypewriterStopsAfterPunctuation(float seconds, int visible)
        {
            Assert.That(Typewriter.VisibleLengthAt("あ、い", _spec, seconds), Is.EqualTo(visible));
        }

        [TestCase(0.25f, 3)]
        [TestCase(0.75f, 3)]
        [TestCase(0.85f, 4)]
        public void ARunOfPunctuationStopsOnceAtItsEnd(float seconds, int visible)
        {
            Assert.That(Typewriter.VisibleLengthAt("あ……い", _spec, seconds), Is.EqualTo(visible));
        }

        [Test]
        public void TheDurationCountsThePause()
        {
            Assert.That(Typewriter.DurationOf("あ、い", _spec), Is.EqualTo(0.7f).Within(0.0001f));
            Assert.That(Typewriter.DurationOf("あいう", _spec), Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(Typewriter.DurationOf(string.Empty, _spec), Is.Zero);
        }

        [Test]
        public void TickingShowsMoreOfTheLine()
        {
            var typewriter = new Typewriter(_spec);
            typewriter.Begin("あ、い");

            typewriter.Tick(0.15f);
            Assert.That(typewriter.VisibleText, Is.EqualTo("あ、"));
            Assert.That(typewriter.IsComplete, Is.False);

            typewriter.Tick(0.6f);
            Assert.That(typewriter.VisibleText, Is.EqualTo("あ、い"));
            Assert.That(typewriter.IsComplete, Is.True);
        }

        [Test]
        public void CompletingShowsTheWholeLineAtOnce()
        {
            var typewriter = new Typewriter(_spec);
            typewriter.Begin("あ、いうえお");

            typewriter.Complete();

            Assert.That(typewriter.VisibleText, Is.EqualTo("あ、いうえお"));
            Assert.That(typewriter.VisibleCharacters, Is.EqualTo(6));
            Assert.That(typewriter.IsComplete, Is.True);
        }

        [Test]
        public void BeginningANewLineStartsFromItsFirstCharacter()
        {
            var typewriter = new Typewriter(_spec);
            typewriter.Begin("abc");
            typewriter.Complete();

            typewriter.Begin("xyz");

            Assert.That(typewriter.VisibleText, Is.EqualTo("x"));
        }

        [Test]
        public void ZeroCharactersPerSecondShowsEverythingAtOnce()
        {
            var typewriter = new Typewriter(new TypewriterSpec(0f));
            typewriter.Begin("あ、い");

            Assert.That(typewriter.IsComplete, Is.True);
            Assert.That(typewriter.Duration, Is.Zero);
        }

        [Test]
        public void ACharacterMadeOfTwoCharsIsNeverCutInHalf()
        {
            const string text = "\U0001F600a";

            Assert.That(Typewriter.VisibleLengthAt(text, _spec, 0f), Is.EqualTo(2));
            Assert.That(Typewriter.VisibleLengthAt(text, _spec, 0.15f), Is.EqualTo(3));
        }

        [Test]
        public void ChangingTheSpeedAppliesToTheShownLine()
        {
            var typewriter = new Typewriter(_spec);
            typewriter.Begin("abcd");
            typewriter.Tick(0.16f);
            Assert.That(typewriter.VisibleCharacters, Is.EqualTo(2));

            typewriter.Spec = new TypewriterSpec(20f, 0.5f, "、。…");

            Assert.That(typewriter.VisibleCharacters, Is.EqualTo(4));
        }

        [Test]
        public void TheMessageJsonCarriesTheTypewriterValues()
        {
            const string text = "{\"charactersPerSecond\": 12.5, \"punctuationPauseSeconds\": 0.4, \"punctuation\": \"。\", "
                + "\"backlogCapacity\": 3, \"autoWaitSeconds\": 2, \"skipIntervalSeconds\": 0.1}";

            var spec = MessageJson.Parse(text, "message.json");

            Assert.That(spec.Typewriter.CharactersPerSecond, Is.EqualTo(12.5f));
            Assert.That(spec.Typewriter.PunctuationPauseSeconds, Is.EqualTo(0.4f));
            Assert.That(spec.Typewriter.Punctuation, Is.EqualTo("。"));
            Assert.That(spec.BacklogCapacity, Is.EqualTo(3));
            Assert.That(spec.AutoWaitSeconds, Is.EqualTo(2f));
            Assert.That(spec.SkipIntervalSeconds, Is.EqualTo(0.1f));
        }

        [Test]
        public void AnEmptyMessageJsonUsesTheDefaults()
        {
            var spec = MessageJson.Parse("{}", "message.json");

            Assert.That(spec.Typewriter.CharactersPerSecond, Is.EqualTo(TypewriterSpec.DefaultCharactersPerSecond));
            Assert.That(spec.Typewriter.Punctuation, Is.EqualTo(TypewriterSpec.DefaultPunctuation));
            Assert.That(spec.BacklogCapacity, Is.EqualTo(MessageSpec.DefaultBacklogCapacity));
        }

        [Test]
        public void ANegativeSpeedIsRefusedWithItsItem()
        {
            var e = Assert.Throws<TuningJsonException>(() => MessageJson.Parse("{\"charactersPerSecond\": -1}", "message.json"));

            Assert.That(e.Item, Is.EqualTo(MessageJson.CharactersPerSecondItem));
        }
    }
}

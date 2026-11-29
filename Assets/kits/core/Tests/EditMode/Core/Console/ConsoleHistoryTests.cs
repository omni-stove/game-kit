using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ConsoleHistoryTests
    {
        private static readonly string[] _abc = { "a", "b", "c" };
        private static readonly string[] _bc = { "b", "c" };
        private static readonly string[] _aba = { "a", "b", "a" };

        [Test]
        public void OlderWalksBackAndStopsAtTheOldest()
        {
            var history = Filled();

            Assert.That(history.Older(), Is.EqualTo("c"));
            Assert.That(history.Older(), Is.EqualTo("b"));
            Assert.That(history.Older(), Is.EqualTo("a"));
            Assert.That(history.Older(), Is.EqualTo("a"));
        }

        [Test]
        public void NewerWalksForwardThenBackToAnEmptyLine()
        {
            var history = Filled();
            history.Older();
            history.Older();
            history.Older();

            Assert.That(history.Newer(), Is.EqualTo("b"));
            Assert.That(history.Newer(), Is.EqualTo("c"));
            Assert.That(history.Newer(), Is.Empty);
            Assert.That(history.Newer(), Is.Empty);
            Assert.That(history.Older(), Is.EqualTo("c"));
        }

        [Test]
        public void AddingGoesBackToTheNewestEnd()
        {
            var history = Filled();
            history.Older();
            history.Older();

            history.Add("d");

            Assert.That(history.Older(), Is.EqualTo("d"));
        }

        [Test]
        public void KeepsTrimmedLinesAndDropsBlankAndRepeatedOnes()
        {
            var history = new ConsoleHistory();

            history.Add(" a ");
            history.Add("a");
            history.Add("   ");
            history.Add("b");
            history.Add("a");

            Assert.That(history.Entries, Is.EqualTo(_aba));
        }

        [Test]
        public void DropsTheOldestPastTheLimit()
        {
            var history = new ConsoleHistory(2);

            history.Add("a");
            history.Add("b");
            history.Add("c");

            Assert.That(history.Entries, Is.EqualTo(_bc));
        }

        [Test]
        public void AZeroLimitKeepsNothing()
        {
            var history = new ConsoleHistory(0);

            history.Add("a");

            Assert.That(history.Entries, Is.Empty);
            Assert.That(history.Older(), Is.Null);
            Assert.That(history.Newer(), Is.Empty);
        }

        [Test]
        public void ClearForgetsEverything()
        {
            var history = Filled();

            history.Clear();

            Assert.That(history.Entries, Is.Empty);
            Assert.That(history.Older(), Is.Null);
        }

        [Test]
        public void TheDefaultLimitIsTheSpecDefault()
        {
            Assert.That(new ConsoleHistory().Limit, Is.EqualTo(32));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ConsoleHistory(-1));
            Assert.Throws<ArgumentNullException>(() => new ConsoleHistory().Add(null));
            Assert.That(Filled().Entries, Is.EqualTo(_abc));
        }

        private static ConsoleHistory Filled()
        {
            var history = new ConsoleHistory();
            history.Add("a");
            history.Add("b");
            history.Add("c");
            return history;
        }
    }
}

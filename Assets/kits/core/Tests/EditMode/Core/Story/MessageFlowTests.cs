using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class MessageFlowTests
    {
        private static readonly string[] _newestFirst = { "line.3", "line.2" };

        private static MessageSpec Spec(float autoWaitSeconds = 1f, float skipIntervalSeconds = 0f, int backlogCapacity = 10)
        {
            return new MessageSpec(new TypewriterSpec(10f, 0.5f, "、。"), backlogCapacity, autoWaitSeconds, skipIntervalSeconds);
        }

        [Test]
        public void ReadOnlySkipPassesReadLinesAndStopsAtTheFirstUnreadOne()
        {
            var readLog = new StoryReadLog();
            readLog.MarkRead("cellar", 0);
            var flow = new MessageFlow(Spec(), readLog);
            var stopped = 0;
            flow.SkipStopped += () => stopped++;
            flow.Skip = MessageSkipMode.ReadOnly;

            flow.Show("cellar", 0, new StoryLine("line.read"), "読んだ台詞");

            Assert.That(flow.WasRead, Is.True);
            Assert.That(flow.IsSkipping, Is.True);
            Assert.That(flow.Typewriter.IsComplete, Is.True);
            Assert.That(flow.Tick(0.01f), Is.True);

            flow.Show("cellar", 1, new StoryLine("line.unread"), "まだ読んでいない台詞");

            Assert.That(flow.WasRead, Is.False);
            Assert.That(flow.IsSkipping, Is.False);
            Assert.That(flow.Skip, Is.EqualTo(MessageSkipMode.Off));
            Assert.That(stopped, Is.EqualTo(1));
            Assert.That(flow.Tick(0.01f), Is.False);
        }

        [Test]
        public void TheSameLineIsReadOnceShownSoTheNextPassSkipsIt()
        {
            var flow = new MessageFlow(Spec());

            flow.Show("cellar", 4, new StoryLine("line.a"), "a");
            flow.Clear();
            flow.Skip = MessageSkipMode.ReadOnly;
            flow.Show("cellar", 4, new StoryLine("line.a"), "a");

            Assert.That(flow.WasRead, Is.True);
            Assert.That(flow.Tick(0.01f), Is.True);
        }

        [Test]
        public void TurningOnReadOnlySkipOnAnUnreadLineDoesNotSkipIt()
        {
            var flow = new MessageFlow(Spec());
            flow.Show("cellar", 0, new StoryLine("line.a"), "abc");

            flow.Skip = MessageSkipMode.ReadOnly;

            Assert.That(flow.IsSkipping, Is.False);
            Assert.That(flow.Tick(0.01f), Is.False);
        }

        [Test]
        public void SkippingEverythingPassesUnreadLinesToo()
        {
            var flow = new MessageFlow(Spec()) { Skip = MessageSkipMode.All };

            flow.Show("cellar", 7, new StoryLine("line.unread"), "abc");

            Assert.That(flow.WasRead, Is.False);
            Assert.That(flow.Tick(0.01f), Is.True);
        }

        [Test]
        public void SkippingWaitsTheIntervalBetweenLines()
        {
            var flow = new MessageFlow(Spec(skipIntervalSeconds: 0.1f)) { Skip = MessageSkipMode.All };
            flow.Show("cellar", 0, new StoryLine("line.a"), "abc");

            Assert.That(flow.Tick(0.05f), Is.False);
            Assert.That(flow.Tick(0.06f), Is.True);
            Assert.That(flow.HasLine, Is.False);
        }

        [Test]
        public void PressingShowsTheWholeLineFirstAndThenAdvances()
        {
            var flow = new MessageFlow(Spec());
            flow.Show("cellar", 0, new StoryLine("line.a"), "あ、いうえお");

            Assert.That(flow.IsWaitingForAdvance, Is.False);
            Assert.That(flow.Press(), Is.EqualTo(MessagePress.ShowedAll));
            Assert.That(flow.IsWaitingForAdvance, Is.True);
            Assert.That(flow.Press(), Is.EqualTo(MessagePress.Advance));
            Assert.That(flow.HasLine, Is.False);
            Assert.That(flow.Press(), Is.EqualTo(MessagePress.None));
        }

        [Test]
        public void PressingWhileSkippingOnlyStopsTheSkip()
        {
            var flow = new MessageFlow(Spec()) { Skip = MessageSkipMode.All };
            flow.Show("cellar", 0, new StoryLine("line.a"), "abc");

            Assert.That(flow.Press(), Is.EqualTo(MessagePress.StoppedSkipping));
            Assert.That(flow.HasLine, Is.True);
            Assert.That(flow.Skip, Is.EqualTo(MessageSkipMode.Off));
        }

        [Test]
        public void AutoAdvancesOnlyAfterTheWholeLineHasWaited()
        {
            var flow = new MessageFlow(Spec(autoWaitSeconds: 1f)) { Auto = true };
            flow.Show("cellar", 0, new StoryLine("line.a"), "ab");

            Assert.That(flow.Tick(0.05f), Is.False);
            Assert.That(flow.Typewriter.IsComplete, Is.False);

            // 全文はこの Tick の 0.1 秒の所で出るので、待ちに数えるのは残りの約 0.5 秒だけ。
            Assert.That(flow.Tick(0.55f), Is.False);
            Assert.That(flow.Typewriter.IsComplete, Is.True);

            Assert.That(flow.Tick(0.6f), Is.True);
        }

        [Test]
        public void WithoutAutoAShownLineWaitsForThePress()
        {
            var flow = new MessageFlow(Spec());
            flow.Show("cellar", 0, new StoryLine("line.a"), "ab");

            Assert.That(flow.Tick(100f), Is.False);
            Assert.That(flow.IsWaitingForAdvance, Is.True);
        }

        [Test]
        public void ShownLinesGoToTheBacklogNewestFirstUpToItsCapacity()
        {
            var flow = new MessageFlow(Spec(backlogCapacity: 2));

            flow.Show("cellar", 0, new StoryLine("line.1", "speaker.a"), "1");
            flow.Show("cellar", 1, new StoryLine("line.2", "speaker.b"), "2");
            flow.Show("cellar", 2, new StoryLine("line.3"), "3");

            Assert.That(flow.Backlog.Count, Is.EqualTo(2));
            Assert.That(flow.Backlog.Entries.Select(e => e.LineKey).ToArray(), Is.EqualTo(_newestFirst));
            Assert.That(flow.Backlog[0].SpeakerKey, Is.Empty);
            Assert.That(flow.Backlog[1].SpeakerKey, Is.EqualTo("speaker.b"));
        }
    }
}

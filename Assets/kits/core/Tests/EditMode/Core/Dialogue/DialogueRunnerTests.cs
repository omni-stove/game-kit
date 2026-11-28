using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class DialogueRunnerTests
    {
        private static readonly string[] _weatherOnly = { "choice.king.weather" };
        private static readonly string[] _weatherAndDragon = { "choice.king.weather", "choice.king.dragon" };
        private static readonly string[] _everyChoice = { "choice.king.weather", "choice.king.dragon", "choice.king.reward" };

        private static DialogueDefinition King() => DialogueJson.Parse(DialogueJsonTests.Text, "dialogues.json").Find("king");

        [Test]
        public void AChoiceWithAConditionShowsOnlyOnceItsFlagIsRaised()
        {
            var flags = new StoryFlags();
            var runner = new DialogueRunner(King(), flags);

            Assert.That(runner.Current.Id, Is.EqualTo("greet"));
            Assert.That(LineKeys(runner.Choices), Is.EqualTo(_weatherOnly));

            flags.Set("heardRumor", 1);
            Assert.That(LineKeys(runner.Choices), Is.EqualTo(_weatherAndDragon));

            flags.Set("dragonsSlain", 1);
            Assert.That(LineKeys(runner.Choices), Is.EqualTo(_everyChoice));
        }

        [Test]
        public void ChoosingChangesTheFlagsAndGoesToTheChoicesNode()
        {
            var flags = new StoryFlags();
            flags.Set("heardRumor", 1);
            flags.Set("favor", 1);
            var runner = new DialogueRunner(King(), flags);
            var entered = new List<string>();
            runner.NodeEntered += node => entered.Add(node.Id);

            Assert.That(runner.Choose(1), Is.EqualTo(DialogueRefusal.None));

            Assert.That(runner.Current.Id, Is.EqualTo("dragon"));
            Assert.That(flags.Get("askedKing"), Is.EqualTo(1));
            Assert.That(flags.Get("favor"), Is.EqualTo(3));
            Assert.That(entered, Is.EqualTo(new List<string> { "dragon" }));
        }

        [Test]
        public void ANodeWithChoicesCannotBeSkipped()
        {
            var runner = new DialogueRunner(King(), new StoryFlags());

            Assert.That(runner.Advance(), Is.EqualTo(DialogueRefusal.ChoiceRequired));
            Assert.That(runner.Current.Id, Is.EqualTo("greet"));
        }

        [Test]
        public void ANodeWhoseChoicesAreAllHiddenGoesOnToItsNext()
        {
            var nodes = new[]
            {
                new DialogueNode("ask", "line.ask", null, "end", new[] { new DialogueChoice("choice.secret", "end", new[] { new StoryFlagCondition("knowsSecret") }) }),
                new DialogueNode("end", "line.end"),
            };
            var runner = new DialogueRunner(new DialogueDefinition("hidden", nodes), new StoryFlags());

            Assert.That(runner.Choices, Is.Empty);
            Assert.That(runner.Advance(), Is.EqualTo(DialogueRefusal.None));
            Assert.That(runner.Current.Id, Is.EqualTo("end"));
        }

        [Test]
        public void TheDialogueEndsAfterANodeOrChoiceWithoutNext()
        {
            var flags = new StoryFlags();
            flags.Set("dragonsSlain", 2);
            var runner = new DialogueRunner(King(), flags);
            var finished = 0;
            runner.Finished += () => finished++;

            Assert.That(runner.Choose(1), Is.EqualTo(DialogueRefusal.None));

            Assert.That(runner.IsFinished, Is.True);
            Assert.That(runner.Current, Is.Null);
            Assert.That(runner.Choices, Is.Empty);
            Assert.That(finished, Is.EqualTo(1));
            Assert.That(runner.Advance(), Is.EqualTo(DialogueRefusal.Finished));
            Assert.That(runner.Choose(0), Is.EqualTo(DialogueRefusal.Finished));
        }

        [Test]
        public void WalkingThroughLinesEndsAtTheLastNode()
        {
            var runner = new DialogueRunner(King(), new StoryFlags());

            Assert.That(runner.Choose(0), Is.EqualTo(DialogueRefusal.None));
            Assert.That(runner.Current.Id, Is.EqualTo("bye"));
            Assert.That(runner.Current.SpeakerKey, Is.EqualTo("speaker.king"));
            Assert.That(runner.Current.LineKey, Is.EqualTo("line.king.bye"));
            Assert.That(runner.Advance(), Is.EqualTo(DialogueRefusal.None));
            Assert.That(runner.IsFinished, Is.True);
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void AChoiceThatIsNotShownCannotBeChosen(int index)
        {
            var flags = new StoryFlags();
            var runner = new DialogueRunner(King(), flags);

            Assert.That(runner.Choose(index), Is.EqualTo(DialogueRefusal.UnknownChoice));
            Assert.That(runner.Current.Id, Is.EqualTo("greet"));
            Assert.That(flags.Count, Is.Zero);
        }

        [Test]
        public void ADialogueWithKeysTheRulesDoNotKnowIsRefusedBeforeItStarts()
        {
            var nodes = new[]
            {
                new DialogueNode("ask", "line.ask", null, null, new[] { new DialogueChoice("choice.open", null, null, new[] { new StoryFlagChange("doors", "setBit", 2) }) }),
            };
            var dialogue = new DialogueDefinition("door", nodes);
            var rules = StoryFlagRules.Default.WithOperation("setBit", (flag, bit) => flag | (1 << bit));

            Assert.Throws<ArgumentException>(() => new DialogueRunner(dialogue, new StoryFlags()));
            Assert.That(new DialogueRunner(dialogue, new StoryFlags(), rules).Current.Id, Is.EqualTo("ask"));
        }

        private static string[] LineKeys(IReadOnlyList<DialogueChoice> choices)
        {
            return choices.Select(choice => choice.LineKey).ToArray();
        }
    }
}

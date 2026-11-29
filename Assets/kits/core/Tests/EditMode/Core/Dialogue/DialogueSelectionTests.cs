using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class DialogueSelectionTests
    {
        private static DialogueDefinition King() => DialogueJson.Parse(DialogueJsonTests.Text, "dialogues.json").Find("king");

        private static DialogueRunner EveryChoice(bool wrapSelection = DialogueSpec.DefaultWrapSelection)
        {
            var flags = new StoryFlags();
            flags.Set("heardRumor", 1);
            flags.Set("dragonsSlain", 1);
            return new DialogueRunner(King(), flags, null, wrapSelection);
        }

        [Test]
        public void TheFirstShownChoiceIsSelectedWhenANodeIsEntered()
        {
            var runner = new DialogueRunner(King(), new StoryFlags());

            Assert.That(runner.Selected, Is.Zero);
            Assert.That(runner.SelectedChoice.LineKey, Is.EqualTo("choice.king.weather"));
        }

        [Test]
        public void MovingWalksThroughTheShownChoicesAndWrapsAtTheEnds()
        {
            var runner = EveryChoice();

            Assert.That(runner.MoveSelection(1), Is.True);
            Assert.That(runner.SelectedChoice.LineKey, Is.EqualTo("choice.king.dragon"));
            Assert.That(runner.MoveSelection(1), Is.True);
            Assert.That(runner.Selected, Is.EqualTo(2));
            Assert.That(runner.MoveSelection(1), Is.True);
            Assert.That(runner.Selected, Is.Zero);
            Assert.That(runner.MoveSelection(-1), Is.True);
            Assert.That(runner.Selected, Is.EqualTo(2));
        }

        [Test]
        public void WithoutWrappingTheSelectionStopsAtTheEnds()
        {
            var runner = EveryChoice(wrapSelection: false);

            Assert.That(runner.MoveSelection(-1), Is.False);
            Assert.That(runner.Selected, Is.Zero);
            Assert.That(runner.MoveSelection(5), Is.True);
            Assert.That(runner.Selected, Is.EqualTo(2));
            Assert.That(runner.MoveSelection(1), Is.False);
            Assert.That(runner.Selected, Is.EqualTo(2));
        }

        [Test]
        public void SelectionChangedIsRaisedOnlyWhenTheSelectionChanges()
        {
            var runner = EveryChoice();
            var changed = new List<string>();
            runner.SelectionChanged += choice => changed.Add(choice.LineKey);

            Assert.That(runner.Select(0), Is.False);
            Assert.That(runner.Select(2), Is.True);
            Assert.That(runner.Select(2), Is.False);
            Assert.That(runner.MoveSelection(0), Is.False);

            Assert.That(changed, Is.EqualTo(new List<string> { "choice.king.reward" }));
        }

        [TestCase(-1)]
        [TestCase(3)]
        public void AChoiceThatIsNotShownCannotBeSelected(int index)
        {
            var runner = EveryChoice();

            Assert.That(runner.Select(index), Is.False);
            Assert.That(runner.Selected, Is.Zero);
        }

        [Test]
        public void TheSameChoiceStaysSelectedWhenAnEarlierChoiceAppears()
        {
            var nodes = new[]
            {
                new DialogueNode("door", "line.door", null, null, new[]
                {
                    new DialogueChoice("choice.secret", null, new[] { new StoryFlagCondition("knowsSecret") }),
                    new DialogueChoice("choice.open"),
                    new DialogueChoice("choice.leave"),
                }),
            };
            var flags = new StoryFlags();
            var runner = new DialogueRunner(new DialogueDefinition("door", nodes), flags);

            Assert.That(runner.Select(1), Is.True);
            flags.Set("knowsSecret", 1);

            Assert.That(runner.Selected, Is.EqualTo(2));
            Assert.That(runner.SelectedChoice.LineKey, Is.EqualTo("choice.leave"));
        }

        [Test]
        public void TheFirstChoiceIsSelectedWhenTheSelectedChoiceIsHidden()
        {
            var runner = EveryChoice();
            Assert.That(runner.Select(1), Is.True);

            runner.Flags.Set("heardRumor", 0);

            Assert.That(runner.Selected, Is.Zero);
            Assert.That(runner.SelectedChoice.LineKey, Is.EqualTo("choice.king.weather"));
        }

        [Test]
        public void ConfirmChoosesTheSelectedChoice()
        {
            var flags = new StoryFlags();
            flags.Set("heardRumor", 1);
            flags.Set("favor", 1);
            var runner = new DialogueRunner(King(), flags);

            Assert.That(runner.MoveSelection(1), Is.True);
            Assert.That(runner.Confirm(), Is.EqualTo(DialogueRefusal.None));

            Assert.That(runner.Current.Id, Is.EqualTo("dragon"));
            Assert.That(flags.Get("favor"), Is.EqualTo(3));
        }

        [Test]
        public void ANodeWithoutChoicesHasNoSelectionAndIsNotConfirmed()
        {
            var runner = new DialogueRunner(King(), new StoryFlags());
            Assert.That(runner.Confirm(), Is.EqualTo(DialogueRefusal.None));

            Assert.That(runner.Current.Id, Is.EqualTo("bye"));
            Assert.That(runner.Selected, Is.EqualTo(-1));
            Assert.That(runner.SelectedChoice, Is.Null);
            Assert.That(runner.Select(0), Is.False);
            Assert.That(runner.MoveSelection(1), Is.False);
            Assert.That(runner.Confirm(), Is.EqualTo(DialogueRefusal.NoChoices));
            Assert.That(runner.Current.Id, Is.EqualTo("bye"));

            Assert.That(runner.Advance(), Is.EqualTo(DialogueRefusal.None));
            Assert.That(runner.Confirm(), Is.EqualTo(DialogueRefusal.Finished));
        }

        [Test]
        public void TheSelectionStartsOverAtTheFirstChoiceOfTheNextNode()
        {
            var nodes = new[]
            {
                new DialogueNode("first", "line.first", null, null, new[] { new DialogueChoice("choice.a", "second"), new DialogueChoice("choice.b", "second") }),
                new DialogueNode("second", "line.second", null, null, new[] { new DialogueChoice("choice.c"), new DialogueChoice("choice.d") }),
            };
            var runner = new DialogueRunner(new DialogueDefinition("two", nodes), new StoryFlags());

            Assert.That(runner.Select(1), Is.True);
            Assert.That(runner.Confirm(), Is.EqualTo(DialogueRefusal.None));

            Assert.That(runner.Current.Id, Is.EqualTo("second"));
            Assert.That(runner.Selected, Is.Zero);
            Assert.That(runner.SelectedChoice.LineKey, Is.EqualTo("choice.c"));
        }
    }
}

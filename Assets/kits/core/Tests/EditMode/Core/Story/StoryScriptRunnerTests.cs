using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StoryScriptRunnerTests
    {
        internal const string Text = "{\"scripts\": [{\"id\": \"cellar\", \"commands\": ["
            + "{\"type\": \"line\", \"speakerKey\": \"speaker.detective\", \"speakerId\": \"detective\", \"lineKey\": \"line.cellar.enter\", \"expressionId\": \"calm\"},"
            + "{\"type\": \"choice\", \"options\": ["
            + "  {\"lineKey\": \"choice.ask\", \"to\": \"ask\"},"
            + "  {\"lineKey\": \"choice.accuse\", \"to\": \"accuse\", \"conditions\": [{\"flag\": \"foundKnife\", \"comparison\": \"atLeast\", \"value\": 1}]}"
            + "]},"
            + "{\"type\": \"line\", \"label\": \"ask\", \"lineKey\": \"line.cellar.ask\"},"
            + "{\"type\": \"set\", \"changes\": [{\"flag\": \"asked\", \"operation\": \"add\", \"value\": 1}]},"
            + "{\"type\": \"jump\", \"to\": \"done\"},"
            + "{\"type\": \"line\", \"label\": \"accuse\", \"speakerKey\": \"speaker.detective\", \"lineKey\": \"line.cellar.accuse\"},"
            + "{\"type\": \"take\", \"itemId\": \"knife\", \"otherwise\": \"done\"},"
            + "{\"type\": \"wait\", \"seconds\": 0.5},"
            + "{\"type\": \"give\", \"itemId\": \"badge\", \"count\": 2},"
            + "{\"type\": \"end\", \"label\": \"done\"}"
            + "]}]}";

        private static readonly string[] _cellarTypes =
        {
            StoryCommands.LineId, StoryCommands.ChoiceId, StoryCommands.LineId, StoryCommands.SetId, StoryCommands.JumpId,
            StoryCommands.LineId, StoryCommands.TakeId, StoryCommands.WaitId, StoryCommands.GiveId, StoryCommands.EndId,
        };

        private static readonly string[] _presentItems = { "evidenceId" };
        private static readonly string[] _askOnly = { "choice.ask" };
        private static readonly string[] _askAndAccuse = { "choice.ask", "choice.accuse" };
        private static readonly string[] _goOnly = { "choice.go" };

        private static StoryScript Cellar() => StoryScriptJson.Parse(Text, "story-scripts.json").Find("cellar");

        [Test]
        public void TheCommandsAreReadInOrderWithTheirLabels()
        {
            var cellar = Cellar();

            Assert.That(cellar.Commands.Select(c => c.Type).ToArray(), Is.EqualTo(_cellarTypes));
            Assert.That(cellar.IndexOf("ask"), Is.EqualTo(2));
            Assert.That(cellar.IndexOf("accuse"), Is.EqualTo(5));
            Assert.That(cellar.IndexOf("done"), Is.EqualTo(9));
            Assert.That(cellar.IndexOf("nowhere"), Is.EqualTo(-1));

            var give = (StoryItemChange)cellar.Commands[8].Data;
            Assert.That(give.ItemId, Is.EqualTo("badge"));
            Assert.That(give.Count, Is.EqualTo(2));
            Assert.That(((StoryItemChange)cellar.Commands[6].Data).Count, Is.EqualTo(StoryItemChange.DefaultCount));
        }

        [Test]
        public void ALineStopsTheRunnerWithItsKeysAndExpression()
        {
            var runner = new StoryScriptRunner(Cellar(), new StoryFlags(), items: new Items());
            var shown = new List<string>();
            runner.LineShown += line => shown.Add(line.LineKey);

            runner.Start();

            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Line));
            Assert.That(runner.Index, Is.Zero);
            Assert.That(runner.Line.SpeakerKey, Is.EqualTo("speaker.detective"));
            Assert.That(runner.Line.LineKey, Is.EqualTo("line.cellar.enter"));
            Assert.That(runner.Line.ExpressionId, Is.EqualTo("calm"));
            Assert.That(runner.Line.SpeakerId, Is.EqualTo("detective"));
            Assert.That(((StoryLine)Cellar().Commands[5].Data).SpeakerId, Is.Empty, "a line may name no speaker");
            Assert.That(shown, Is.EqualTo(new List<string> { "line.cellar.enter" }));
        }

        [Test]
        public void AChoiceShowsOnlyTheOptionsWhoseFlagsPass()
        {
            var flags = new StoryFlags();
            var runner = new StoryScriptRunner(Cellar(), flags, items: new Items());
            runner.Start();
            runner.Advance();

            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Choice));
            Assert.That(runner.Options.Select(o => o.LineKey).ToArray(), Is.EqualTo(_askOnly));

            flags.Set("foundKnife", 1);
            runner.Start(1);

            Assert.That(runner.Options.Select(o => o.LineKey).ToArray(), Is.EqualTo(_askAndAccuse));
        }

        [Test]
        public void ChoosingJumpsToTheLabelAndTheFlagChangeAndJumpRunWithoutStopping()
        {
            var flags = new StoryFlags();
            var runner = new StoryScriptRunner(Cellar(), flags, items: new Items());
            var finished = 0;
            runner.Finished += () => finished++;
            runner.Start();
            runner.Advance();

            Assert.That(runner.Choose(0), Is.EqualTo(StoryRefusal.None));
            Assert.That(runner.Line.LineKey, Is.EqualTo("line.cellar.ask"));
            Assert.That(runner.Index, Is.EqualTo(2));

            Assert.That(runner.Advance(), Is.EqualTo(StoryRefusal.None));
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Finished));
            Assert.That(runner.Index, Is.EqualTo(runner.Script.Commands.Count));
            Assert.That(flags.Get("asked"), Is.EqualTo(1));
            Assert.That(finished, Is.EqualTo(1));
        }

        [Test]
        public void TakingTheItemWaitsAndThenGivesTheReward()
        {
            var flags = new StoryFlags();
            flags.Set("foundKnife", 1);
            var items = new Items();
            items.Add("knife", 1);
            var runner = new StoryScriptRunner(Cellar(), flags, items: items);
            runner.Start();
            runner.Advance();
            runner.Choose(1);

            Assert.That(runner.Line.LineKey, Is.EqualTo("line.cellar.accuse"));
            runner.Advance();

            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Waiting));
            Assert.That(runner.WaitRemaining, Is.EqualTo(0.5f));
            Assert.That(items.CountOf("knife"), Is.Zero);

            runner.Tick(0.25f);
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Waiting));
            Assert.That(items.CountOf("badge"), Is.Zero);

            runner.Tick(0.25f);
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Finished));
            Assert.That(items.CountOf("badge"), Is.EqualTo(2));
        }

        [Test]
        public void TakingAMissingItemGoesToTheOtherwiseLabelAndTakesNothing()
        {
            var flags = new StoryFlags();
            flags.Set("foundKnife", 1);
            var items = new Items();
            var runner = new StoryScriptRunner(Cellar(), flags, items: items);
            runner.Start();
            runner.Advance();
            runner.Choose(1);
            runner.Advance();

            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Finished));
            Assert.That(items.CountOf("badge"), Is.Zero);
        }

        [Test]
        public void GivingMoreThanFitsGivesNothing()
        {
            var script = new StoryScript("gift", new[] { new StoryCommand(StoryCommands.GiveId, new StoryItemChange("badge", 3)) });
            var items = new Items { Room = 2 };

            new StoryScriptRunner(script, new StoryFlags(), items: items).Start();

            Assert.That(items.CountOf("badge"), Is.Zero);
        }

        [Test]
        public void AdvancingDuringAChoiceIsRefused()
        {
            var runner = new StoryScriptRunner(Cellar(), new StoryFlags(), items: new Items());

            Assert.That(runner.Advance(), Is.EqualTo(StoryRefusal.NotStarted));

            runner.Start();
            runner.Advance();

            Assert.That(runner.Advance(), Is.EqualTo(StoryRefusal.WrongState));
            Assert.That(runner.Choose(5), Is.EqualTo(StoryRefusal.UnknownChoice));
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Choice));
        }

        [Test]
        public void AChoiceWithNoOptionToShowIsPassed()
        {
            var hidden = new StoryOption("choice.secret", conditions: new[] { new StoryFlagCondition("secret") });
            var script = new StoryScript("s", new[]
            {
                new StoryCommand(StoryCommands.ChoiceId, new StoryChoice(new[] { hidden })),
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.after")),
            });
            var runner = new StoryScriptRunner(script, new StoryFlags());

            runner.Start();

            Assert.That(runner.Line.LineKey, Is.EqualTo("line.after"));
        }

        [Test]
        public void AGameAddsACommandTypeByIdAndResumesFromIt()
        {
            var presented = new List<string>();
            var present = new StoryCommandType<string>(
                "present",
                _presentItems,
                (fields, rules) => SpecJsonReader.RequireText(fields, "evidenceId"),
                (evidenceId, runner) =>
                {
                    presented.Add(evidenceId);
                    return StoryStep.Suspend;
                });
            var commands = StoryCommandSet.Default.With(present);
            const string text = "{\"scripts\": [{\"id\": \"trial\", \"commands\": ["
                + "{\"type\": \"present\", \"evidenceId\": \"knife\"},"
                + "{\"type\": \"line\", \"lineKey\": \"line.trial.wrong\"},"
                + "{\"type\": \"line\", \"label\": \"right\", \"lineKey\": \"line.trial.right\"}"
                + "]}]}";
            var trial = StoryScriptJson.Parse(text, "trial.json", commands).Find("trial");
            var runner = new StoryScriptRunner(trial, new StoryFlags(), commands);
            StoryCommand suspended = null;
            runner.Suspended += command => suspended = command;

            runner.Start();

            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Suspended));
            Assert.That(presented, Is.EqualTo(new List<string> { "knife" }));
            Assert.That(suspended.Type, Is.EqualTo("present"));
            Assert.That(commands.Ids, Does.Contain("present"));

            Assert.That(runner.Resume("right"), Is.EqualTo(StoryRefusal.None));
            Assert.That(runner.Line.LineKey, Is.EqualTo("line.trial.right"));
        }

        [Test]
        public void ACommandTypeTheSetDoesNotKnowIsRefusedWithItsItem()
        {
            const string text = "{\"scripts\": [{\"id\": \"trial\", \"commands\": [{\"type\": \"present\"}]}]}";

            var e = Assert.Throws<TuningJsonException>(() => StoryScriptJson.Parse(text, "trial.json"));

            Assert.That(e.Item, Is.EqualTo("scripts[0].commands[0].type"));
        }

        [Test]
        public void AnItemOfAnotherCommandTypeIsRefused()
        {
            const string text = "{\"scripts\": [{\"id\": \"s\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"l\", \"seconds\": 1}]}]}";

            var e = Assert.Throws<TuningJsonException>(() => StoryScriptJson.Parse(text, "s.json"));

            Assert.That(e.Item, Is.EqualTo("scripts[0].commands[0].seconds"));
        }

        [Test]
        public void AJumpToAnUnknownLabelIsRefusedWhenRead()
        {
            const string text = "{\"scripts\": [{\"id\": \"s\", \"commands\": [{\"type\": \"jump\", \"to\": \"nowhere\"}]}]}";

            var e = Assert.Throws<TuningJsonException>(() => StoryScriptJson.Parse(text, "s.json"));

            Assert.That(e.Item, Is.EqualTo("scripts[0]"));
            Assert.That(e.Message, Does.Contain("nowhere"));
        }

        [Test]
        public void AnUnknownComparisonIsRefusedWithItsItem()
        {
            const string text = "{\"scripts\": [{\"id\": \"s\", \"commands\": ["
                + "{\"type\": \"jump\", \"to\": \"end\", \"conditions\": [{\"flag\": \"f\", \"comparison\": \"bigger\"}]},"
                + "{\"type\": \"end\", \"label\": \"end\"}]}]}";

            var e = Assert.Throws<TuningJsonException>(() => StoryScriptJson.Parse(text, "s.json"));

            Assert.That(e.Item, Is.EqualTo("scripts[0].commands[0].conditions[0].comparison"));
        }

        [Test]
        public void AScriptThatGivesItemsNeedsItems()
        {
            Assert.Throws<ArgumentException>(() => new StoryScriptRunner(Cellar(), new StoryFlags()));
        }

        [Test]
        public void AJumpThatLoopsWithoutStoppingIsCaught()
        {
            var script = new StoryScript("loop", new[] { new StoryCommand(StoryCommands.JumpId, new StoryJump("top"), "top") });
            var runner = new StoryScriptRunner(script, new StoryFlags());

            Assert.Throws<InvalidOperationException>(() => runner.Start());
        }

        [Test]
        public void ADuplicatedLabelIsRefused()
        {
            Assert.Throws<ArgumentException>(() => new StoryScript("s", new[]
            {
                new StoryCommand(StoryCommands.LineId, new StoryLine("a"), "here"),
                new StoryCommand(StoryCommands.LineId, new StoryLine("b"), "here"),
            }));
        }

        [Test]
        public void ACommandHoldingTheWrongDataIsRefusedBeforeRunning()
        {
            var script = new StoryScript("s", new[] { new StoryCommand(StoryCommands.LineId, new StoryWait(1f)) });

            Assert.Throws<ArgumentException>(() => new StoryScriptRunner(script, new StoryFlags()));
        }

        [Test]
        public void StartingAtALabelRunsFromThere()
        {
            var runner = new StoryScriptRunner(Cellar(), new StoryFlags(), items: new Items());

            runner.Start("accuse");

            Assert.That(runner.Line.LineKey, Is.EqualTo("line.cellar.accuse"));
            Assert.That(runner.Index, Is.EqualTo(5));
        }

        [Test]
        public void SkippingAnEventPassesLinesAndWaitsButRunsChangesAndJumpsUntilAChoice()
        {
            var script = new StoryScript("skip", new[]
            {
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.a")),
                new StoryCommand(StoryCommands.WaitId, new StoryWait(1f)),
                new StoryCommand(StoryCommands.SetId, new StoryChanges(new[] { new StoryFlagChange("seen", StoryFlagRules.AddKey, 1) })),
                new StoryCommand(StoryCommands.JumpId, new StoryJump("later")),
                new StoryCommand(StoryCommands.ChoiceId, new StoryChoice(new[] { new StoryOption("choice.skipped") })),
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.b"), "later"),
                new StoryCommand(StoryCommands.GiveId, new StoryItemChange("badge", 2)),
                new StoryCommand(StoryCommands.TakeId, new StoryItemChange("coin")),
                new StoryCommand(StoryCommands.ChoiceId, new StoryChoice(new[] { new StoryOption("choice.go") })),
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.c")),
            });
            var flags = new StoryFlags();
            var items = new Items();
            items.Add("coin", 1);
            var runner = new StoryScriptRunner(script, flags, items: items);
            var shown = new List<string>();
            var choices = 0;
            runner.LineShown += line => shown.Add(line.LineKey);
            runner.ChoicesShown += options => choices++;
            runner.Start();

            Assert.That(runner.SkipEvent(), Is.EqualTo(StoryRefusal.None));

            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Choice));
            Assert.That(runner.Index, Is.EqualTo(8));
            Assert.That(runner.Line, Is.Null);
            Assert.That(runner.Options.Select(o => o.LineKey).ToArray(), Is.EqualTo(_goOnly));
            Assert.That(shown, Is.EqualTo(new List<string> { "line.a" }));
            Assert.That(choices, Is.EqualTo(1));
            Assert.That(flags.Get("seen"), Is.EqualTo(1));
            Assert.That(items.CountOf("badge"), Is.EqualTo(2));
            Assert.That(items.CountOf("coin"), Is.Zero);
        }

        [Test]
        public void SkipReachedUntilIsTrueOnlyWhenTheSkipPassedTheUntilPosition()
        {
            var script = new StoryScript("until", new[]
            {
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.a")),
                new StoryCommand(StoryCommands.JumpId, new StoryJump("far")),
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.b"), "mid"),
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.c")),
                new StoryCommand(StoryCommands.ChoiceId, new StoryChoice(new[] { new StoryOption("choice.go") }), "far"),
            });
            var runner = new StoryScriptRunner(script, new StoryFlags());
            runner.Start();
            Assert.That(runner.SkipReachedUntil, Is.False);

            runner.SkipEvent();
            Assert.That(runner.SkipReachedUntil, Is.False);

            runner.Start();
            runner.SkipEvent("mid");
            Assert.That(runner.SkipReachedUntil, Is.False);

            runner.Start();
            runner.SkipEvent("far");
            Assert.That(runner.SkipReachedUntil, Is.True);

            runner.Start();
            runner.SkipEvent();
            Assert.That(runner.SkipReachedUntil, Is.False);
        }

        [Test]
        public void SkippingFromAWaitStopsAtASuspendingCommandAndSkippingAgainGoesOnFromTheNextCommand()
        {
            var intro = new CutsceneSpec("intro", new[] { new CameraShot("wide", "cam.a", 1f) });
            var commands = StoryCommandSet.Default;
            foreach (var type in StoryCutsceneCommands.Types(id => id == "intro" ? intro : null))
            {
                commands = commands.With(type);
            }

            var script = new StoryScript("skip", new[]
            {
                new StoryCommand(StoryCommands.WaitId, new StoryWait(2f)),
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.a")),
                new StoryCommand(StoryCutsceneCommands.CutsceneId, new StoryCutscene("intro")),
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.b")),
                new StoryCommand(StoryCommands.EndId, StoryEnd.Instance),
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.c")),
            });
            var runner = new StoryScriptRunner(script, new StoryFlags(), commands);
            var shown = new List<string>();
            var suspended = new List<string>();
            var finished = 0;
            runner.LineShown += line => shown.Add(line.LineKey);
            runner.Suspended += command => suspended.Add(command.Type);
            runner.Finished += () => finished++;
            runner.Start();

            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Waiting));
            Assert.That(runner.SkipEvent(), Is.EqualTo(StoryRefusal.None));
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Suspended));
            Assert.That(runner.Index, Is.EqualTo(2));
            Assert.That(runner.WaitRemaining, Is.Zero);
            Assert.That(suspended, Is.EqualTo(new List<string> { StoryCutsceneCommands.CutsceneId }));

            Assert.That(runner.SkipEvent(), Is.EqualTo(StoryRefusal.None));
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Finished));
            Assert.That(runner.Index, Is.EqualTo(script.Commands.Count));
            Assert.That(finished, Is.EqualTo(1));
            Assert.That(shown, Is.Empty);
        }

        [Test]
        public void SkippingUntilALabelRunsThatCommandAsUsual()
        {
            var script = new StoryScript("skip", new[]
            {
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.a")),
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.b")),
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.c"), "here"),
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.d")),
            });
            var runner = new StoryScriptRunner(script, new StoryFlags());
            var shown = new List<string>();
            runner.LineShown += line => shown.Add(line.LineKey);
            runner.Start();

            Assert.That(runner.SkipEvent("here"), Is.EqualTo(StoryRefusal.None));

            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Line));
            Assert.That(runner.Index, Is.EqualTo(2));
            Assert.That(runner.Line.LineKey, Is.EqualTo("line.c"));
            Assert.That(shown, Is.EqualTo(new List<string> { "line.a", "line.c" }));

            Assert.Throws<ArgumentException>(() => runner.SkipEvent("nowhere"));
            Assert.That(runner.Index, Is.EqualTo(2));

            Assert.That(runner.SkipEvent(), Is.EqualTo(StoryRefusal.None));
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Finished));
            Assert.That(shown, Is.EqualTo(new List<string> { "line.a", "line.c" }));
        }

        [Test]
        public void SkippingIsRefusedBeforeTheStartDuringAChoiceAndAfterTheEnd()
        {
            var script = new StoryScript("skip", new[]
            {
                new StoryCommand(StoryCommands.ChoiceId, new StoryChoice(new[] { new StoryOption("choice.go") })),
            });
            var runner = new StoryScriptRunner(script, new StoryFlags());

            Assert.That(runner.SkipEvent(), Is.EqualTo(StoryRefusal.NotStarted));

            runner.Start();
            Assert.That(runner.SkipEvent(), Is.EqualTo(StoryRefusal.WrongState));
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Choice));

            runner.Choose(0);
            Assert.That(runner.SkipEvent(), Is.EqualTo(StoryRefusal.Finished));
        }

        [Test]
        public void SkippingALoopOfLinesIsCaught()
        {
            var script = new StoryScript("loop", new[]
            {
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.a"), "top"),
                new StoryCommand(StoryCommands.JumpId, new StoryJump("top")),
            });
            var runner = new StoryScriptRunner(script, new StoryFlags());
            runner.Start();

            Assert.Throws<InvalidOperationException>(() => runner.SkipEvent());
        }

        private sealed class Items : IStoryItems
        {
            private readonly Dictionary<string, int> _counts = new Dictionary<string, int>(StringComparer.Ordinal);

            public int Room { get; set; } = int.MaxValue;

            public int CountOf(string itemId)
            {
                return _counts.TryGetValue(itemId, out var count) ? count : 0;
            }

            public int RoomFor(string itemId)
            {
                return Room;
            }

            public int Add(string itemId, int count)
            {
                var added = Math.Min(count, Room);
                _counts[itemId] = CountOf(itemId) + added;
                return added;
            }

            public int Remove(string itemId, int count)
            {
                var removed = Math.Min(count, CountOf(itemId));
                _counts[itemId] = CountOf(itemId) - removed;
                return removed;
            }
        }
    }
}

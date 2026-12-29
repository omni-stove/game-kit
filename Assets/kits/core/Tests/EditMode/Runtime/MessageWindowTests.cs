using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // Edit Mode では Update が走らないので、MessageWindow.Tick を直接呼ぶ。
    public sealed class MessageWindowTests
    {
        private const string ScriptId = "window";
        private const float AutoWaitSeconds = 0.5f;

        private GameObject _object;
        private MessageWindow _window;

        [SetUp]
        public void SetUp()
        {
            _object = new GameObject("MessageWindowTest");
            _window = _object.AddComponent<MessageWindow>();
            _window.Use(new MessageFlow(new MessageSpec(new TypewriterSpec(0f), autoWaitSeconds: AutoWaitSeconds)));
        }

        [TearDown]
        public void TearDown()
        {
            if (_object != null)
            {
                Object.DestroyImmediate(_object);
            }
        }

        [Test]
        public void TickWaitsForTheAutoWaitAndThenGoesToTheNextLine()
        {
            var runner = Bind(Line("line.a"), Line("line.b"));
            _window.Auto = true;
            runner.Start();

            _window.Tick(0.4f);
            Assert.That(runner.Index, Is.EqualTo(0));

            _window.Tick(0.2f);
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Line));
            Assert.That(runner.Index, Is.EqualTo(1));
            Assert.That(_window.Flow.Line.LineKey, Is.EqualTo("line.b"));
        }

        [Test]
        public void TickCountsDownAWaitAndShowsTheLineAfterIt()
        {
            var runner = Bind(Line("line.a"), Wait(2f), Line("line.b"));
            runner.Start();
            Assert.That(_window.Press(), Is.EqualTo(MessagePress.Advance));
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Waiting));

            _window.Tick(1f);
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Waiting));
            Assert.That(runner.WaitRemaining, Is.EqualTo(1f).Within(1e-5f));

            _window.Tick(1f);
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Line));
            Assert.That(runner.Index, Is.EqualTo(2));
            Assert.That(_window.Flow.HasLine, Is.True);
        }

        [Test]
        public void WhileTheRunnerIsNotOnALineTheShownLineIsNotLetGo()
        {
            var runner = Bind(Line("line.a"), Wait(5f), Line("line.b"));
            _window.Auto = true;
            runner.Start();

            // ゲームが窓を通さずに runner を進めると、窓には前の台詞が残ったまま runner は待ちに入る。
            runner.Advance();
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Waiting));

            _window.Tick(1f);

            Assert.That(_window.Flow.HasLine, Is.True, "the auto wait does not run out while there is no line to go on to");
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Waiting));
            Assert.That(runner.WaitRemaining, Is.EqualTo(4f).Within(1e-5f));
        }

        [Test]
        public void TickWithoutAScriptDoesNothingAndRefusesABadTime()
        {
            Assert.DoesNotThrow(() => _window.Tick(1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _window.Tick(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _window.Tick(float.NaN));
        }

        [Test]
        public void TypingALineShowsItsRubyOnceTheWholeBaseIsOut()
        {
            var table = new StringTable(new Dictionary<string, string> { ["line.a"] = "古い｜書庫《しょこ》だ" });
            _window.Use(new MessageFlow(new MessageSpec(new TypewriterSpec(10f))));
            _window.Use(new TextLookup(() => table));
            Bind(Line("line.a")).Start();
            var view = (StandInMessageWindowView)_window.View;

            _window.Tick(0.25f);
            Assert.That(view.Body, Is.EqualTo("古い書"));
            Assert.That(view.RubyBody.Spans, Is.Empty);
            Assert.That(view.RubyBody.HasRuby, Is.True);

            _window.Tick(0.1f);
            Assert.That(view.Body, Is.EqualTo("古い書庫"));
            Assert.That(view.RubyBody.Spans[0].Reading, Is.EqualTo("しょこ"));

            _window.Press();
            Assert.That(view.Body, Is.EqualTo("古い書庫だ"));
        }

        [Test]
        public void TheSpeakerShowsItsRubyFromTheFirstCharacterOfTheLine()
        {
            var table = new StringTable(new Dictionary<string, string> { ["line.a"] = "ようこそ", ["character.a"] = "｜月村《つきむら》先生" });
            _window.Use(new MessageFlow(new MessageSpec(new TypewriterSpec(10f))));
            _window.Use(new TextLookup(() => table));
            Bind(new StoryCommand(StoryCommands.LineId, new StoryLine("line.a", "character.a"))).Start();
            var view = (StandInMessageWindowView)_window.View;

            Assert.That(view.Body, Is.EqualTo("よ"));
            Assert.That(view.Speaker, Is.EqualTo("月村先生"));
            Assert.That(view.RubySpeaker.Spans[0].Reading, Is.EqualTo("つきむら"));
        }

        [Test]
        public void AViewWithoutRubyGetsTheTextsWithoutTheMarks()
        {
            var view = _object.AddComponent<PlainView>();

            view.ShowRuby(RubyText.Parse("｜月村《つきむら》先生"), RubyText.Parse("｜書庫《しょこ》よ"), true);

            Assert.That(view.Shown, Is.EqualTo("月村先生/書庫よ"));
        }

        private sealed class PlainView : MessageWindowView
        {
            public string Shown { get; private set; }

            public override void Show(string speaker, string body, bool waitingForAdvance)
            {
                Shown = speaker + "/" + body;
            }

            public override void Hide()
            {
            }
        }

        private StoryScriptRunner Bind(params StoryCommand[] commands)
        {
            var runner = new StoryScriptRunner(new StoryScript(ScriptId, commands), new StoryFlags(), StoryCommandSet.Default);
            _window.Bind(runner);
            return runner;
        }

        private static StoryCommand Line(string lineKey)
        {
            return new StoryCommand(StoryCommands.LineId, new StoryLine(lineKey));
        }

        private static StoryCommand Wait(float seconds)
        {
            return new StoryCommand(StoryCommands.WaitId, new StoryWait(seconds));
        }
    }
}

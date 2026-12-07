using System.Collections.Generic;
using Adv.Core;
using Adv.Runtime;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Adv.Tests
{
    // EditMode では Awake も MessageWindow の Update も呼ばれないので、Begin で内容を渡して始め、Tick に操作を渡して Play と同じ手順で進める。
    public sealed class BootstrapTests
    {
        // 立ち絵の出入りを 1 回で見せ終えるのに足りる秒数
        private const float LongSeconds = 100f;

        private readonly List<string> _logs = new List<string>();
        private Bootstrap _bootstrap;
        private Camera _camera;

        [SetUp]
        public void SetUp()
        {
            _bootstrap = new GameObject("Adv").AddComponent<Bootstrap>();
            _camera = new GameObject("Camera").AddComponent<Camera>();
            _bootstrap.Wire(null, null, _camera);
            _logs.Clear();
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            if (_bootstrap != null)
            {
                Object.DestroyImmediate(_bootstrap.gameObject);
            }

            if (_camera != null)
            {
                Object.DestroyImmediate(_camera.gameObject);
            }
        }

        [Test]
        public void BeginHandsTheProgressToTheGameAndShowsThePlaceAndTheFirstSpeaker()
        {
            var started = new List<CaseProgress>();
            var stagesSeen = new List<string>();
            _bootstrap.GameStarted += progress =>
            {
                started.Add(progress);
                progress.StageStarted += run => stagesSeen.Add(run.Stage.Id);
            };

            _bootstrap.Begin(TestNovel.Read());

            Assert.That(started, Is.EqualTo(new[] { _bootstrap.Progress }));
            Assert.That(stagesSeen, Is.EqualTo(new[] { "opening" }), "the game is handed the progress before the first stage starts");
            Assert.That(_bootstrap.Novel.Stage.Id, Is.EqualTo("opening"));
            Assert.That(_logs, Does.Contain("[Adv] chapter 'ch1' stage 'opening' (novel) started"));

            var stage = _bootstrap.Stage;
            Assert.That(stage.PlaceId, Is.EqualTo("cellar"));
            Assert.That(stage.Background, Is.Not.Null);
            Assert.That(stage.Background.GetComponent<StandInTint>(), Is.Not.Null, "an empty look builds a stand-in background");
            Assert.That(stage.CharacterId, Is.EqualTo("detective"));
            Assert.That(stage.ExpressionId, Is.EqualTo("calm"));
            Assert.That(stage.Portrait, Is.Not.Null);

            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("line.1"));
            Assert.That(_camera.orthographic, Is.True);
            Assert.That(_camera.orthographicSize, Is.EqualTo(_bootstrap.Look.ViewHeight / 2f));
        }

        [Test]
        public void AdvancingShowsTheWholeLineThenTheNextAndTheGivenEvidence()
        {
            _bootstrap.Begin(TestNovel.Read());

            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("line.1"), "the first press shows the whole line");
            Assert.That(_bootstrap.Window.Flow.IsWaitingForAdvance, Is.True);

            _bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("line.2"));
            Assert.That(_bootstrap.Progress.Evidence.Has("knife"), Is.True);
            Assert.That(_logs, Does.Contain("[Adv] evidence 'knife' obtained"));
            Assert.That(_bootstrap.Stage.EvidenceId, Is.EqualTo("knife"));
            Assert.That(_bootstrap.Stage.EvidenceIcon, Is.Not.Null);
            Assert.That(_bootstrap.Stage.CharacterId, Is.EqualTo("witness"), "the next speaker replaces the detective");
            Assert.That(_bootstrap.Stage.ExpressionId, Is.EqualTo("nervous"));

            _bootstrap.Tick(null, _bootstrap.Look.EvidenceShowSeconds + 0.01f);
            Assert.That(_bootstrap.Stage.EvidenceIcon, Is.Null, "the icon goes away after the configured seconds");
        }

        [Test]
        public void ChoicesAreMovedThroughChosenAndLogged()
        {
            _bootstrap.Begin(TestNovel.Read());
            NextLine();
            NextLine();

            Assert.That(_bootstrap.IsChoosing, Is.True);
            var choices = (StandInChoiceView)_bootstrap.Choices;
            Assert.That(choices.IsVisible, Is.True);
            Assert.That(choices.Options, Is.EqualTo(new[] { "option.press", "option.leave" }), "without a text table the keys are shown");
            Assert.That(choices.Selected, Is.Zero);

            _bootstrap.Tick(NovelCommand.Down, 0f);
            Assert.That(_bootstrap.SelectedOption, Is.EqualTo(1));
            _bootstrap.Tick(NovelCommand.Down, 0f);
            Assert.That(_bootstrap.SelectedOption, Is.Zero, "moving past the last option wraps to the first");
            _bootstrap.Tick(NovelCommand.Up, 0f);
            Assert.That(_bootstrap.SelectedOption, Is.EqualTo(1));
            Assert.That(choices.Selected, Is.EqualTo(1));

            _bootstrap.Tick(NovelCommand.Advance, 0f);

            Assert.That(_logs, Does.Contain("[Adv] stage 'opening' chose option 1 'option.leave'"));
            Assert.That(_bootstrap.IsChoosing, Is.False);
            Assert.That(choices.IsVisible, Is.False);
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("line.leave"));
            Assert.That(_bootstrap.Stage.CharacterId, Is.EqualTo("witness"), "a speaker without a portrait leaves the stage as it is");
        }

        [Test]
        public void TheBacklogOpensWithTheReadLinesAndHoldsTheStoryWhileOpen()
        {
            _bootstrap.Begin(TestNovel.Read());
            NextLine();

            _bootstrap.Tick(NovelCommand.Backlog, 0f);

            Assert.That(_bootstrap.IsBacklogOpen, Is.True);
            Assert.That(_bootstrap.Window.enabled, Is.False, "the window stops typing and auto while the backlog is open");
            var backlog = (StandInBacklogView)_bootstrap.Backlog;
            Assert.That(backlog.IsVisible, Is.True);
            Assert.That(backlog.Lines, Has.Count.EqualTo(2));
            Assert.That(backlog.Lines[0].Body, Is.EqualTo("line.2"), "the newest line comes first");
            Assert.That(backlog.Lines[0].Speaker, Is.EqualTo("character.witness"));
            Assert.That(backlog.Lines[1].Body, Is.EqualTo("line.1"));

            _bootstrap.Tick(NovelCommand.Up, 0f);
            Assert.That(_bootstrap.BacklogSelected, Is.EqualTo(1));
            _bootstrap.Tick(NovelCommand.Up, 0f);
            Assert.That(_bootstrap.BacklogSelected, Is.EqualTo(1), "the oldest line is the end");
            Assert.That(backlog.Selected, Is.EqualTo(1));

            _bootstrap.Tick(NovelCommand.Advance, 0f);
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("line.2"), "advancing does nothing while the backlog is open");

            _bootstrap.Tick(NovelCommand.Cancel, 0f);

            Assert.That(_bootstrap.IsBacklogOpen, Is.False);
            Assert.That(backlog.IsVisible, Is.False);
            Assert.That(_bootstrap.Window.enabled, Is.True);
        }

        [Test]
        public void TheBacklogKeyClosesTheBacklogItOpened()
        {
            _bootstrap.Begin(TestNovel.Read());

            _bootstrap.Tick(NovelCommand.Backlog, 0f);
            Assert.That(_bootstrap.IsBacklogOpen, Is.True);
            _bootstrap.Tick(NovelCommand.Backlog, 0f);
            Assert.That(_bootstrap.IsBacklogOpen, Is.False);
        }

        [Test]
        public void AutoAndSkipAreToggledAndLogged()
        {
            _bootstrap.Begin(TestNovel.Read());

            _bootstrap.Tick(NovelCommand.Auto, 0f);
            Assert.That(_bootstrap.Window.Auto, Is.True);
            Assert.That(_logs, Does.Contain("[Adv] auto on"));
            _bootstrap.Tick(NovelCommand.Auto, 0f);
            Assert.That(_bootstrap.Window.Auto, Is.False);
            Assert.That(_logs, Does.Contain("[Adv] auto off"));

            _bootstrap.Tick(NovelCommand.Skip, 0f);
            Assert.That(_bootstrap.Window.Skip, Is.EqualTo(MessageSkipMode.Off), "skipping read lines stops at once on a line read for the first time");
            Assert.That(_logs, Does.Contain("[Adv] skipping read lines off"));
        }

        [Test]
        public void FinishingAStageMovesToTheNextPlaceAndFinishingTheCaseIsLogged()
        {
            _bootstrap.Begin(TestNovel.Read());
            NextLine();
            NextLine();
            _bootstrap.Tick(NovelCommand.Advance, 0f);
            Assert.That(_bootstrap.Stage.CharacterId, Is.EqualTo("detective"));
            _bootstrap.Tick(null, LongSeconds);

            NextLine();

            Assert.That(_logs, Does.Contain("[Adv] stage 'opening' finished"));
            Assert.That(_logs, Does.Contain("[Adv] chapter 'ch1' stage 'closing' (novel) started"));
            Assert.That(_bootstrap.Novel.Stage.Id, Is.EqualTo("closing"));
            Assert.That(_bootstrap.Stage.PlaceId, Is.EqualTo("hall"));
            Assert.That(_bootstrap.Stage.IsPortraitMoving, Is.True, "the portrait of the last stage leaves");

            _bootstrap.Tick(null, LongSeconds);
            Assert.That(_bootstrap.Stage.Portrait, Is.Null);

            NextLine();

            Assert.That(_logs, Does.Contain("[Adv] stage 'closing' finished"));
            Assert.That(_logs, Does.Contain("[Adv] chapter 'ch1' finished"));
            Assert.That(_logs, Does.Contain("[Adv] the case is finished"));
            Assert.That(_bootstrap.Progress.IsFinished, Is.True);
            Assert.That(_bootstrap.Novel, Is.Null);
        }

        [Test]
        public void ANewGameStartsTheCaseAgain()
        {
            _bootstrap.Begin(TestNovel.Read());
            var first = _bootstrap.Progress;
            NextLine();

            _bootstrap.NewGame();

            Assert.That(_bootstrap.Progress, Is.Not.SameAs(first));
            Assert.That(_bootstrap.Progress.Evidence.Count, Is.Zero);
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("line.1"));
            Assert.That(_bootstrap.Window.Flow.WasRead, Is.True, "the read lines are kept across new games");
        }

        [Test]
        public void TheCaseIsReadFromTheJsonInTheFields()
        {
            var characters = Text(TestNovel.Characters);
            var places = Text(TestNovel.Places);
            var evidence = Text(TestNovel.Evidence);
            var scripts = Text(TestNovel.Scripts);
            var chapters = Text(TestNovel.Chapters);
            try
            {
                var data = new DataFileSet(ResourcePaths.DataFileNames)
                    .Set(CaseFiles.CharactersFile, characters)
                    .Set(CaseFiles.PlacesFile, places)
                    .Set(CaseFiles.EvidenceFile, evidence)
                    .Set(CaseFiles.ScriptsFile, scripts)
                    .Set(CaseFiles.ChaptersFile, chapters);
                var content = Bootstrap.LoadContent(data);
                Assert.That(content.Chapters[0].Stages, Has.Count.EqualTo(2));
                Assert.That(content.Catalog.FindPlace("hall"), Is.Not.Null);

                data.Set(CaseFiles.ChaptersFile, null);
                var e = Assert.Throws<TuningJsonException>(() => Bootstrap.LoadContent(data));
                Assert.That(e.SourceName, Is.EqualTo("Adv/chapters.json"), "a case has no built-in content, so a missing file is refused");
                Assert.That(e.Message, Does.Contain("'Adv/chapters.json' was not found; an adventure needs every file under Resources/Adv"));
                Assert.Throws<System.ArgumentNullException>(() => Bootstrap.LoadContent(null));
            }
            finally
            {
                Object.DestroyImmediate(characters);
                Object.DestroyImmediate(places);
                Object.DestroyImmediate(evidence);
                Object.DestroyImmediate(scripts);
                Object.DestroyImmediate(chapters);
            }
        }

        [Test]
        public void TickingBeforeBeginIsRefused()
        {
            Assert.Throws<System.InvalidOperationException>(() => _bootstrap.Tick(null, 0f));
            Assert.Throws<System.InvalidOperationException>(() => _bootstrap.NewGame());
            Assert.Throws<System.ArgumentNullException>(() => _bootstrap.Begin(null));
        }

        [Test]
        public void ABadFrameTimeIsRefused()
        {
            _bootstrap.Begin(TestNovel.Read());

            Assert.Throws<System.ArgumentOutOfRangeException>(() => _bootstrap.Tick(null, -1f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => _bootstrap.Tick(null, float.NaN));
        }

        [Test]
        public void ATextTableIsUsedForTheLinesAndTheChoices()
        {
            _bootstrap.Begin(TestNovel.Read());
            _bootstrap.Use(new TextLookup(() => new UpperCaseText()));
            NextLine();
            NextLine();

            Assert.That(((StandInChoiceView)_bootstrap.Choices).Options, Is.EqualTo(new[] { "OPTION.PRESS", "OPTION.LEAVE" }));
        }

        // 文字送りの途中なら全文を見せる押下が要るので、台詞が替わるまで送る。
        private void NextLine()
        {
            var runner = _bootstrap.Novel.Runner;
            var index = runner.Index;
            for (var i = 0; i < 3 && _bootstrap.Novel != null && ReferenceEquals(_bootstrap.Novel.Runner, runner) && runner.Index == index; i++)
            {
                _bootstrap.Tick(NovelCommand.Advance, 0f);
            }
        }

        private static TextAsset Text(string json)
        {
            return new TextAsset(json);
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            _logs.Add(condition);
        }

        // キーを大文字にして返す。キーそのものと見分けて、引いた文が渡ったことを確かめるため。
        private sealed class UpperCaseText : ITextSource
        {
            public bool Contains(string key) => true;

            public string Get(string key) => key.ToUpperInvariant();

            public string Format(string key, params object[] args) => Get(key);

            public string FormatPlural(string key, PluralOperands count, params object[] args) => Get(key);

            public string Resolve(LocalizedText text) => Get(text.Key);
        }
    }
}

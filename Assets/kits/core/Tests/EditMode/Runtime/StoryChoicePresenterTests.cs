using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class StoryChoicePresenterTests
    {
        private static readonly string[] _keys = { "choice.left", "choice.right", "choice.back" };
        private static readonly string[] _texts = { "Left", "Right", "choice.back" };

        private GameObject _host;
        private StandInChoiceView _view;
        private int _created;
        private StoryChoicePresenter _presenter;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("StoryChoicePresenterTests");
            _created = 0;
            _presenter = new StoryChoicePresenter(() =>
            {
                _created++;
                _view = _host.AddComponent<StandInChoiceView>();
                return _view;
            });
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
        }

        [Test]
        public void TheViewIsMadeOnlyWhenAChoiceIsShown()
        {
            var runner = Runner();
            _presenter.Attach(runner);

            Assert.That(_created, Is.Zero, "the first line is not a choice");

            runner.Advance();

            Assert.That(_created, Is.EqualTo(1));
            Assert.That(_presenter.IsChoosing, Is.True);
            Assert.That(_view.IsVisible, Is.True);
            Assert.That(_view.Options, Is.EqualTo(_keys), "without a table the keys are shown");
            Assert.That(_view.Selected, Is.Zero);
        }

        [Test]
        public void TheOptionsAreLookedUpInTheTableAndLookedUpAgainWhenItChanges()
        {
            var runner = Runner();
            _presenter.Attach(runner);
            runner.Advance();

            _presenter.Use(Table(("choice.left", "Left"), ("choice.right", "Right")));

            Assert.That(_view.Options, Is.EqualTo(_texts));
        }

        [Test]
        public void MovingWrapsAndTellsTheCaller()
        {
            var moved = 0;
            _presenter.Moved += () => moved++;
            var runner = Runner();
            _presenter.Attach(runner);

            Assert.That(_presenter.Move(1), Is.False, "nothing to move before the choice");

            runner.Advance();

            Assert.That(_presenter.Move(-1), Is.True);
            Assert.That(_presenter.Selected, Is.EqualTo(2));
            Assert.That(_view.Selected, Is.EqualTo(2));
            _presenter.Move(1);
            Assert.That(_presenter.Selected, Is.Zero);
            Assert.That(moved, Is.EqualTo(2));
        }

        [Test]
        public void ChoosingHidesTheViewBeforeTheScriptMovesOn()
        {
            var runner = Runner();
            var chosen = new List<string>();
            var visibleWhenChosen = true;
            _presenter.Choosing += (index, option) =>
            {
                chosen.Add(index + ":" + option.LineKey);
                visibleWhenChosen = _view.IsVisible;
            };
            _presenter.Attach(runner);
            runner.Advance();
            _presenter.Move(1);

            Assert.That(_presenter.Choose(), Is.True);

            Assert.That(chosen, Is.EqualTo(new List<string> { "1:choice.right" }));
            Assert.That(visibleWhenChosen, Is.False);
            Assert.That(_view.IsVisible, Is.False);
            Assert.That(runner.Line.LineKey, Is.EqualTo("line.right"));
            Assert.That(_presenter.IsChoosing, Is.False);
            Assert.That(_presenter.Choose(), Is.False, "nothing to choose after the choice");
        }

        [Test]
        public void ANewChoiceStartsAtTheFirstOption()
        {
            var runner = Runner();
            _presenter.Attach(runner);
            runner.Advance();
            _presenter.Move(1);
            _presenter.Choose(2);

            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Choice), "the back option goes to the choice again");
            Assert.That(_presenter.Selected, Is.Zero);
            Assert.That(_view.IsVisible, Is.True);
            Assert.That(_view.Selected, Is.Zero);
        }

        [Test]
        public void AttachingDuringAChoiceShowsItAndReleasingHidesIt()
        {
            var runner = Runner();
            runner.Advance();

            _presenter.Attach(runner);

            Assert.That(_view.IsVisible, Is.True);

            _presenter.Release();

            Assert.That(_view.IsVisible, Is.False);
            Assert.That(_presenter.Runner, Is.Null);
            Assert.That(_presenter.IsChoosing, Is.False);
            Assert.That(_presenter.Selected, Is.Zero);
        }

        [Test]
        public void AForgottenScriptNoLongerReachesTheView()
        {
            var runner = Runner();
            _presenter.Attach(runner);
            _presenter.Forget();

            runner.Advance();

            Assert.That(_created, Is.Zero);
            Assert.That(_presenter.Runner, Is.Null);
        }

        [Test]
        public void ChoosingAnOptionThatIsNotShownIsTheCallersMistake()
        {
            var runner = Runner();
            _presenter.Attach(runner);
            runner.Advance();

            Assert.Throws<ArgumentOutOfRangeException>(() => _presenter.Choose(3));
            Assert.Throws<ArgumentOutOfRangeException>(() => _presenter.Choose(-1));
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Choice));
        }

        [Test]
        public void MissingArgumentsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => new StoryChoicePresenter(null));
            Assert.Throws<ArgumentNullException>(() => _presenter.Attach(null));
            Assert.Throws<ArgumentNullException>(() => _presenter.Use(null));
        }

        private static StoryScriptRunner Runner()
        {
            var script = new StoryScript("s", new[]
            {
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.first")),
                new StoryCommand(StoryCommands.ChoiceId, new StoryChoice(new[]
                {
                    new StoryOption("choice.left", "left"),
                    new StoryOption("choice.right", "right"),
                    new StoryOption("choice.back", "ask"),
                }), "ask"),
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.left"), "left"),
                new StoryCommand(StoryCommands.EndId, StoryEnd.Instance),
                new StoryCommand(StoryCommands.LineId, new StoryLine("line.right"), "right"),
            });
            var runner = new StoryScriptRunner(script, new StoryFlags());
            runner.Start();
            return runner;
        }

        private static TextLookup Table(params (string Key, string Text)[] entries)
        {
            var map = new Dictionary<string, string>();
            foreach (var (key, text) in entries)
            {
                map[key] = text;
            }

            var table = new StringTable(map);
            return new TextLookup(() => table);
        }
    }
}

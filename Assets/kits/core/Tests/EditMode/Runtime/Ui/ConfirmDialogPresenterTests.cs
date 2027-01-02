using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class ConfirmDialogPresenterTests
    {
        private static readonly Rect _bounds = new Rect(0f, 0f, 800f, 600f);

        private readonly List<ConfirmAnswer> _answers = new List<ConfirmAnswer>();
        private GameObject _host;
        private StandInConfirmDialogView _view;
        private int _created;
        private ScreenStack _screens;
        private ConfirmDialog _dialog;
        private ConfirmDialogPresenter _presenter;

        [SetUp]
        public void SetUp()
        {
            _answers.Clear();
            _host = new GameObject("ConfirmDialogPresenterTests");
            _created = 0;
            _screens = new ScreenStack();
            _screens.Push("load", selected: 2);
            _dialog = new ConfirmDialog(_screens);
            _presenter = new ConfirmDialogPresenter(_dialog, () =>
            {
                _created++;
                _view = _host.AddComponent<StandInConfirmDialogView>();
                return _view;
            });
        }

        [TearDown]
        public void TearDown()
        {
            _presenter.Dispose();
            _dialog.Dispose();
            Object.DestroyImmediate(_host);
        }

        [Test]
        public void TheViewIsMadeOnlyWhenTheDialogOpens()
        {
            Assert.That(_created, Is.Zero);

            _dialog.Open(Request(false), _answers.Add);

            Assert.That(_created, Is.EqualTo(1));
            Assert.That(_view.IsVisible, Is.True);
            Assert.That(_view.Question, Is.EqualTo("confirm.overwrite"), "without a table the keys are shown");
            Assert.That(_view.Yes, Is.EqualTo("confirm.yes"));
            Assert.That(_view.No, Is.EqualTo("confirm.no"));
            Assert.That(_view.Selected, Is.EqualTo(ConfirmAnswer.Yes));
        }

        [Test]
        public void TheWordsComeFromTheTextSource()
        {
            _dialog.Open(Request(true), _answers.Add);

            _presenter.Use(new StringTable(new Dictionary<string, string>
            {
                ["confirm.overwrite"] = "Overwrite this save?",
                ["confirm.yes"] = "Yes",
                ["confirm.no"] = "No",
            }));

            Assert.That(_view.Question, Is.EqualTo("Overwrite this save?"));
            Assert.That(_view.Yes, Is.EqualTo("Yes"));
            Assert.That(_view.No, Is.EqualTo("No"));
            Assert.That(_view.Selected, Is.EqualTo(ConfirmAnswer.No), "an irreversible request starts on no");
        }

        [Test]
        public void TheKeyboardAndPadMoveOncePerPushAndAnswer()
        {
            _dialog.Open(Request(false), _answers.Add);

            Assert.That(_presenter.Handle(Vector2.down, false, false), Is.True);
            Assert.That(_view.Selected, Is.EqualTo(ConfirmAnswer.No));
            Assert.That(_presenter.Handle(Vector2.down, false, false), Is.False, "holding the stick moves only once");
            Assert.That(_view.Selected, Is.EqualTo(ConfirmAnswer.No));
            Assert.That(_presenter.Handle(new Vector2(0.2f, -0.3f), false, false), Is.False, "a small tilt is no push");
            Assert.That(_presenter.Handle(Vector2.left, false, false), Is.True);
            Assert.That(_view.Selected, Is.EqualTo(ConfirmAnswer.Yes));

            Assert.That(_presenter.Handle(Vector2.zero, true, false), Is.True);

            Assert.That(_answers, Is.EqualTo(new[] { ConfirmAnswer.Yes }));
            Assert.That(_view.IsVisible, Is.False);
            Assert.That(_screens.TopId, Is.EqualTo("load"));
            Assert.That(_screens.Top.Selected, Is.EqualTo(2), "the row below is selected again");
        }

        [Test]
        public void AnAlreadyHeldPushDoesNotMoveTheFirstChoice()
        {
            _presenter.Handle(Vector2.down, false, false);

            _dialog.Open(Request(true), _answers.Add);

            Assert.That(_presenter.Handle(Vector2.down, false, false), Is.False);
            Assert.That(_view.Selected, Is.EqualTo(ConfirmAnswer.No));
        }

        [Test]
        public void TheBackButtonAnswersNo()
        {
            _dialog.Open(Request(false), _answers.Add);

            Assert.That(_presenter.Handle(Vector2.zero, false, true), Is.True);

            Assert.That(_answers, Is.EqualTo(new[] { ConfirmAnswer.No }));
        }

        [TestCase(0f, 1f, -1)]
        [TestCase(0f, -1f, 1)]
        [TestCase(-1f, 0f, -1)]
        [TestCase(1f, 0f, 1)]
        [TestCase(0.4f, 0.4f, 0)]
        [TestCase(0.9f, -0.6f, 1)]
        public void TheStepFollowsTheLargerTilt(float x, float y, int expected)
        {
            Assert.That(ConfirmDialogPresenter.StepOf(new Vector2(x, y)), Is.EqualTo(expected));
        }

        [Test]
        public void TheMouseSelectsByPointingAndAnswersByClicking()
        {
            _dialog.Open(Request(true), _answers.Add);
            var yes = StandInConfirmDialogView.AnswerRect(_bounds, ConfirmAnswer.Yes).center;
            var no = StandInConfirmDialogView.AnswerRect(_bounds, ConfirmAnswer.No).center;

            _view.HandlePointer(_bounds, EventType.Repaint, yes);
            Assert.That(_dialog.Selected, Is.EqualTo(ConfirmAnswer.No), "a cursor resting on yes when the dialog opens changes nothing");

            _view.HandlePointer(_bounds, EventType.MouseMove, yes + Vector2.right);
            Assert.That(_dialog.Selected, Is.EqualTo(ConfirmAnswer.Yes));

            _view.HandlePointer(_bounds, EventType.MouseMove, no);
            Assert.That(_dialog.Selected, Is.EqualTo(ConfirmAnswer.No));

            Assert.That(_view.HandlePointer(_bounds, EventType.MouseDown, no), Is.True, "the click does not reach the screen below");
            Assert.That(_view.HandlePointer(_bounds, EventType.MouseUp, no), Is.True);

            Assert.That(_answers, Is.EqualTo(new[] { ConfirmAnswer.No }));
        }

        [Test]
        public void TheReleaseOfThePressThatOpenedTheDialogIsIgnored()
        {
            _dialog.Open(Request(false), _answers.Add);
            var yes = StandInConfirmDialogView.AnswerRect(_bounds, ConfirmAnswer.Yes).center;

            Assert.That(_view.HandlePointer(_bounds, EventType.MouseUp, yes), Is.True);

            Assert.That(_answers, Is.Empty);
            Assert.That(_dialog.IsOpen, Is.True);
        }

        [Test]
        public void ClickingOutsideThePanelClosesWithNo()
        {
            _dialog.Open(Request(false), _answers.Add);
            var outside = new Vector2(5f, 5f);

            _view.HandlePointer(_bounds, EventType.MouseDown, outside);
            _view.HandlePointer(_bounds, EventType.MouseUp, outside);

            Assert.That(_answers, Is.EqualTo(new[] { ConfirmAnswer.No }));
        }

        [Test]
        public void AScreenAboveTheDialogStopsTheMouseToo()
        {
            _dialog.Open(Request(false), _answers.Add);
            _screens.Push("help", showsBelow: true);
            var no = StandInConfirmDialogView.AnswerRect(_bounds, ConfirmAnswer.No).center;

            Assert.That(_view.Current.AcceptsInput, Is.False);
            Assert.That(_view.HandlePointer(_bounds, EventType.MouseDown, no), Is.False, "the press reaches the screen above");
            Assert.That(_view.HandlePointer(_bounds, EventType.MouseUp, no), Is.False, "the release reaches the screen above");
            _view.HandlePointer(_bounds, EventType.MouseDown, no);
            _view.HandlePointer(_bounds, EventType.MouseUp, no);

            Assert.That(_answers, Is.Empty);

            _screens.Back();
            Assert.That(_view.Current.AcceptsInput, Is.True);
        }

        [Test]
        public void AScreenThatHidesWhatIsBelowHidesTheDialog()
        {
            _dialog.Open(Request(false), _answers.Add);
            _screens.Push("help");

            Assert.That(_view.IsVisible, Is.False);

            _screens.Back();
            Assert.That(_view.IsVisible, Is.True);
        }

        [Test]
        public void ClosingEveryScreenHidesTheDialog()
        {
            _dialog.Open(Request(false), _answers.Add);

            _screens.CloseAll();

            Assert.That(_view.IsVisible, Is.False);
            Assert.That(_answers, Is.EqualTo(new[] { ConfirmAnswer.No }));
        }

        [Test]
        public void ThePanelSitsInTheMiddleOfTheSafeArea()
        {
            var bounds = new Rect(132f, 0f, 2268f, 1107f);

            var panel = StandInConfirmDialogView.PanelRect(bounds);

            Assert.That(panel.center.x, Is.EqualTo(bounds.center.x).Within(1e-3f));
            Assert.That(panel.center.y, Is.EqualTo(bounds.center.y).Within(1e-3f));
            Assert.That(panel.Contains(StandInConfirmDialogView.AnswerRect(bounds, ConfirmAnswer.Yes).center), Is.True);
            Assert.That(panel.Contains(StandInConfirmDialogView.AnswerRect(bounds, ConfirmAnswer.No).max - Vector2.one), Is.True);
            Assert.That(StandInConfirmDialogView.TryAnswerAt(bounds, new Vector2(0f, 0f), out _), Is.False);
        }

        private static ConfirmRequest Request(bool irreversible)
        {
            return new ConfirmRequest("confirm.overwrite", "confirm.yes", "confirm.no", irreversible);
        }
    }
}

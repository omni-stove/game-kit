using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ConfirmDialogTests
    {
        private readonly List<ConfirmAnswer> _answers = new List<ConfirmAnswer>();
        private ScreenStack _screens;
        private ConfirmDialog _dialog;

        [SetUp]
        public void SetUp()
        {
            _answers.Clear();
            _screens = new ScreenStack();
            _screens.Push("load");
            _screens.Select(3);
            _dialog = new ConfirmDialog(_screens);
        }

        [TearDown]
        public void TearDown()
        {
            _dialog.Dispose();
        }

        [Test]
        public void TheRequestHoldsTextKeysOnly()
        {
            var request = new ConfirmRequest(" confirm.overwrite ", "confirm.yes", "confirm.no", irreversible: true);

            Assert.That(request.QuestionKey, Is.EqualTo("confirm.overwrite"));
            Assert.That(request.YesKey, Is.EqualTo("confirm.yes"));
            Assert.That(request.NoKey, Is.EqualTo("confirm.no"));
            Assert.That(request.Irreversible, Is.True);
        }

        [TestCase(null, "y", "n")]
        [TestCase("q", "", "n")]
        [TestCase("q", "y", " ")]
        public void EveryKeyIsNeeded(string question, string yes, string no)
        {
            Assert.That(() => new ConfirmRequest(question, yes, no), Throws.ArgumentException);
        }

        [TestCase(false, ConfirmAnswer.Yes)]
        [TestCase(true, ConfirmAnswer.No)]
        public void AnIrreversibleRequestStartsOnNo(bool irreversible, ConfirmAnswer expected)
        {
            _dialog.Open(Request(irreversible));

            Assert.That(_dialog.Selected, Is.EqualTo(expected));
            Assert.That(_screens.Top.Selected, Is.EqualTo((int)expected));
        }

        [Test]
        public void OpeningStacksTheDialogOverTheScreenBelow()
        {
            ConfirmRequest opened = null;
            _dialog.Opened += request => opened = request;
            var asked = Request(false);

            _dialog.Open(asked);

            Assert.That(opened, Is.SameAs(asked));
            Assert.That(_dialog.IsOpen, Is.True);
            Assert.That(_dialog.AcceptsInput, Is.True);
            Assert.That(_screens.TopId, Is.EqualTo(ConfirmDialog.DefaultScreenId));
            Assert.That(_screens.Accepts("load"), Is.False, "the screen below takes no input");
            Assert.That(_screens.IsVisible("load"), Is.True, "the screen below stays in sight");
        }

        [Test]
        public void MovingWrapsBetweenYesAndNo()
        {
            var moved = new List<ConfirmAnswer>();
            _dialog.Moved += moved.Add;
            _dialog.Open(Request(false));

            Assert.That(_dialog.Move(1), Is.True);
            Assert.That(_dialog.Selected, Is.EqualTo(ConfirmAnswer.No));
            Assert.That(_dialog.Move(1), Is.True);
            Assert.That(_dialog.Selected, Is.EqualTo(ConfirmAnswer.Yes));
            Assert.That(_dialog.Move(-1), Is.True);
            Assert.That(_dialog.Selected, Is.EqualTo(ConfirmAnswer.No));
            Assert.That(_dialog.Move(0), Is.False);
            Assert.That(moved, Is.EqualTo(new[] { ConfirmAnswer.No, ConfirmAnswer.Yes, ConfirmAnswer.No }));
            Assert.That(_screens.Top.Selected, Is.EqualTo((int)ConfirmAnswer.No));
        }

        [Test]
        public void SubmittingAnswersWithTheSelectionAndReturnsToTheRowBelow()
        {
            var answered = new List<ConfirmAnswer>();
            _dialog.Answered += (request, answer) => answered.Add(answer);
            _dialog.Open(Request(false), _answers.Add);
            _dialog.Move(1);

            Assert.That(_dialog.Submit(), Is.True);

            Assert.That(_answers, Is.EqualTo(new[] { ConfirmAnswer.No }));
            Assert.That(answered, Is.EqualTo(new[] { ConfirmAnswer.No }));
            Assert.That(_dialog.IsOpen, Is.False);
            Assert.That(_dialog.Request, Is.Null);
            Assert.That(_screens.TopId, Is.EqualTo("load"));
            Assert.That(_screens.Top.Selected, Is.EqualTo(3));
        }

        [Test]
        public void ClosingAnswersNo()
        {
            _dialog.Open(Request(false), _answers.Add);

            Assert.That(_dialog.Cancel(), Is.True);

            Assert.That(_answers, Is.EqualTo(new[] { ConfirmAnswer.No }));
        }

        [Test]
        public void ARequestIsAnsweredOnlyOnce()
        {
            _dialog.Open(Request(false), _answers.Add);

            Assert.That(_dialog.Answer(ConfirmAnswer.Yes), Is.True);
            Assert.That(_dialog.Answer(ConfirmAnswer.No), Is.False);
            Assert.That(_dialog.Submit(), Is.False);
            Assert.That(_dialog.Cancel(), Is.False);
            Assert.That(_dialog.Move(1), Is.False);

            Assert.That(_answers, Is.EqualTo(new[] { ConfirmAnswer.Yes }));
            Assert.That(_screens.TopId, Is.EqualTo("load"), "answering twice closes no other screen");
        }

        [Test]
        public void AnotherRequestWaitsUntilTheFirstIsAnswered()
        {
            _dialog.Open(Request(false), _answers.Add);

            Assert.That(() => _dialog.Open(Request(true)), Throws.InvalidOperationException);

            _dialog.Cancel();
            _dialog.Open(Request(true), _answers.Add);
            _dialog.Submit();
            Assert.That(_answers, Is.EqualTo(new[] { ConfirmAnswer.No, ConfirmAnswer.No }));
        }

        [Test]
        public void AScreenAboveTheDialogHoldsItsInput()
        {
            _dialog.Open(Request(false), _answers.Add);
            _screens.Push("help");

            Assert.That(_dialog.AcceptsInput, Is.False);
            Assert.That(_dialog.Move(1), Is.False);
            Assert.That(_dialog.Submit(), Is.False);
            Assert.That(_dialog.Select(ConfirmAnswer.No), Is.False);
            Assert.That(_answers, Is.Empty);

            _screens.Back();
            Assert.That(_dialog.Submit(), Is.True);
            Assert.That(_answers, Is.EqualTo(new[] { ConfirmAnswer.Yes }));
        }

        [Test]
        public void ClosingEveryScreenAnswersNoOnce()
        {
            _dialog.Open(Request(false), _answers.Add);

            _screens.CloseAll();

            Assert.That(_answers, Is.EqualTo(new[] { ConfirmAnswer.No }));
            Assert.That(_dialog.IsOpen, Is.False);
            Assert.That(_dialog.Cancel(), Is.False);
            Assert.That(_answers.Count, Is.EqualTo(1));
        }

        [Test]
        public void LeavingTheSceneAnswersNo()
        {
            _dialog.Open(Request(false), _answers.Add);

            _screens.Leave(MenuTransition.Quit);

            Assert.That(_answers, Is.EqualTo(new[] { ConfirmAnswer.No }));
        }

        [Test]
        public void PointingSelectsWithoutAnswering()
        {
            _dialog.Open(Request(true), _answers.Add);

            Assert.That(_dialog.Select(ConfirmAnswer.Yes), Is.True);

            Assert.That(_dialog.Selected, Is.EqualTo(ConfirmAnswer.Yes));
            Assert.That(_answers, Is.Empty);
            Assert.That(_dialog.Select((ConfirmAnswer)5), Is.False);
        }

        [Test]
        public void AScreenAlreadyUsingTheIdLeavesTheDialogClosed()
        {
            _screens.Push(ConfirmDialog.DefaultScreenId);

            Assert.That(() => _dialog.Open(Request(false)), Throws.InvalidOperationException);
            Assert.That(_dialog.IsOpen, Is.False);
        }

        [Test]
        public void ADisposedDialogTakesNoRequest()
        {
            _dialog.Dispose();

            Assert.That(() => _dialog.Open(Request(false)), Throws.TypeOf<ObjectDisposedException>());
        }

        private static ConfirmRequest Request(bool irreversible)
        {
            return new ConfirmRequest("confirm.question", "confirm.yes", "confirm.no", irreversible);
        }
    }
}

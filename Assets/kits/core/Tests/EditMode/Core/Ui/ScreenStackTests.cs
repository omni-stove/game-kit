using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ScreenStackTests
    {
        private readonly List<ScreenStackChange> _changes = new List<ScreenStackChange>();
        private ScreenStack _stack;

        [SetUp]
        public void SetUp()
        {
            _changes.Clear();
            _stack = new ScreenStack();
            _stack.Changed += _changes.Add;
        }

        [Test]
        public void ANewStackIsEmpty()
        {
            Assert.That(_stack.IsEmpty, Is.True);
            Assert.That(_stack.Top, Is.Null);
            Assert.That(_stack.TopId, Is.Null);
            Assert.That(_stack.Back(), Is.False);
            Assert.That(_stack.CloseAll(), Is.False);
            Assert.That(_stack.Select(1), Is.False);
            Assert.That(_changes, Is.Empty);
        }

        [Test]
        public void OnlyTheTopScreenTakesInput()
        {
            _stack.Push("title");
            _stack.Push("options");

            Assert.That(_stack.Count, Is.EqualTo(2));
            Assert.That(_stack.TopId, Is.EqualTo("options"));
            Assert.That(_stack.Accepts("options"), Is.True);
            Assert.That(_stack.Accepts("title"), Is.False);
            Assert.That(_stack.Accepts("missing"), Is.False);
            Assert.That(_stack.Accepts(null), Is.False);
        }

        [Test]
        public void AScreenThatShowsBelowKeepsTheScreenUnderItVisible()
        {
            _stack.Push("title");
            _stack.Push("options");
            _stack.Push("confirm", showsBelow: true);

            Assert.That(_stack.IsVisible("confirm"), Is.True);
            Assert.That(_stack.IsVisible("options"), Is.True, "the dialog shows the screen under it");
            Assert.That(_stack.IsVisible("title"), Is.False, "the options screen covers the title");
            Assert.That(_stack.IsVisible("missing"), Is.False);
        }

        [Test]
        public void GoingBackReturnsWhereTheScreenBelowWasSelected()
        {
            _stack.Push("title");
            _stack.Select(2);
            _stack.Push("load", selected: 0);
            _stack.Select(4);

            Assert.That(_stack.Back(), Is.True);

            Assert.That(_stack.TopId, Is.EqualTo("title"));
            Assert.That(_stack.Top.Selected, Is.EqualTo(2));
            var back = _changes[_changes.Count - 1];
            Assert.That(back.Kind, Is.EqualTo(ScreenStackChangeKind.Back));
            Assert.That(back.Selected, Is.EqualTo(2));
            Assert.That(back.Closed.Count, Is.EqualTo(1));
            Assert.That(back.Closed[0].ScreenId, Is.EqualTo("load"));
            Assert.That(back.Closed[0].Selected, Is.EqualTo(4));
        }

        [Test]
        public void ReplacingSwapsTheTopAndKeepsTheSelectionBelow()
        {
            _stack.Push("title");
            _stack.Select(1);
            _stack.Push("save");

            var entry = _stack.Replace("load", selected: 3);

            Assert.That(_stack.Count, Is.EqualTo(2));
            Assert.That(_stack.Top, Is.SameAs(entry));
            Assert.That(entry.Selected, Is.EqualTo(3));
            Assert.That(_stack.Contains("save"), Is.False);
            var replace = _changes[_changes.Count - 1];
            Assert.That(replace.Kind, Is.EqualTo(ScreenStackChangeKind.Replace));
            Assert.That(replace.Closed[0].ScreenId, Is.EqualTo("save"));

            _stack.Back();
            Assert.That(_stack.Top.Selected, Is.EqualTo(1));
        }

        [Test]
        public void ReplacingOnAnEmptyStackOnlyPushes()
        {
            _stack.Replace("title");

            Assert.That(_stack.TopId, Is.EqualTo("title"));
            Assert.That(_changes[0].Closed, Is.Empty);
        }

        [Test]
        public void ReplacingTheTopWithItselfStartsItOver()
        {
            _stack.Push("title", selected: 2);

            _stack.Replace("title");

            Assert.That(_stack.Count, Is.EqualTo(1));
            Assert.That(_stack.Top.Selected, Is.Zero);
        }

        [Test]
        public void CloseAllClosesFromTheTop()
        {
            _stack.Push("title");
            _stack.Push("options");

            Assert.That(_stack.CloseAll(), Is.True);

            Assert.That(_stack.IsEmpty, Is.True);
            var change = _changes[_changes.Count - 1];
            Assert.That(change.Kind, Is.EqualTo(ScreenStackChangeKind.CloseAll));
            Assert.That(change.Top, Is.Null);
            Assert.That(change.Selected, Is.EqualTo(MenuFocus.None));
            Assert.That(change.Closed[0].ScreenId, Is.EqualTo("options"));
            Assert.That(change.Closed[1].ScreenId, Is.EqualTo("title"));
        }

        [Test]
        public void LeavingClosesEverythingAndPassesTheTransitionOn()
        {
            _stack.Push("title");
            var transition = MenuTransition.Switch("range");

            _stack.Leave(transition);

            Assert.That(_stack.IsEmpty, Is.True);
            var change = _changes[_changes.Count - 1];
            Assert.That(change.Kind, Is.EqualTo(ScreenStackChangeKind.Leave));
            Assert.That(change.Transition, Is.SameAs(transition));
            Assert.That(change.Closed.Count, Is.EqualTo(1));
            Assert.That(() => _stack.Leave(null), Throws.TypeOf<ArgumentNullException>());
        }

        [Test]
        public void TheSameScreenCannotBeOpenedTwice()
        {
            _stack.Push("title");
            _stack.Push("options");

            Assert.That(() => _stack.Push(" title "), Throws.InvalidOperationException);
            Assert.That(() => _stack.Replace("title"), Throws.InvalidOperationException);
            Assert.That(_stack.Count, Is.EqualTo(2), "a refused screen leaves the stack as it was");
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("  ")]
        public void AScreenNeedsAnId(string screenId)
        {
            Assert.That(() => _stack.Push(screenId), Throws.ArgumentException);
            Assert.That(() => _stack.Replace(screenId), Throws.ArgumentException);
        }

        [Test]
        public void IdsAreTrimmed()
        {
            var entry = _stack.Push(" title ");

            Assert.That(entry.ScreenId, Is.EqualTo("title"));
            Assert.That(_stack.Accepts(" title"), Is.True);
        }

        [Test]
        public void TheSelectionOfAnyOpenScreenCanBeRead()
        {
            _stack.Push("title", selected: 2);
            _stack.Push("options");

            Assert.That(_stack.SelectedOf("title"), Is.EqualTo(2));
            Assert.That(_stack.SelectedOf("missing"), Is.EqualTo(MenuFocus.None));
        }

        [Test]
        public void EveryMoveIsReportedWithTheNewTop()
        {
            _stack.Push("title");
            _stack.Push("options", showsBelow: true);

            Assert.That(_changes.Count, Is.EqualTo(2));
            Assert.That(_changes[1].Kind, Is.EqualTo(ScreenStackChangeKind.Push));
            Assert.That(_changes[1].Top.ScreenId, Is.EqualTo("options"));
            Assert.That(_changes[1].Top.ShowsBelow, Is.True);
            Assert.That(_changes[1].Closed, Is.Empty);
        }
    }
}

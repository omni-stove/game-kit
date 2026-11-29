using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class AutoPauseTests
    {
        private const int _gamepad = 7;
        private const int _keyboard = 3;

        [Test]
        public void LosingFocusOpensThePause()
        {
            var pause = new AutoPause(AutoPauseSpec.Default);

            Assert.That(pause.OnFocusChanged(false, false), Is.True);
        }

        [Test]
        public void GainingFocusNeverOpensOrClosesThePause()
        {
            var pause = new AutoPause(AutoPauseSpec.Default);

            Assert.That(pause.OnFocusChanged(true, false), Is.False);
            Assert.That(pause.OnFocusChanged(true, true), Is.False);
        }

        [Test]
        public void SuspendingTheAppOpensThePause()
        {
            var pause = new AutoPause(AutoPauseSpec.Default);

            Assert.That(pause.OnSuspendChanged(true, false), Is.True);
            Assert.That(pause.OnSuspendChanged(false, false), Is.False);
            Assert.That(pause.OnSuspendChanged(false, true), Is.False);
        }

        [Test]
        public void LosingTheUsedControllerOpensThePause()
        {
            var pause = new AutoPause(AutoPauseSpec.Default);
            pause.NoteUsed(_gamepad);

            Assert.That(pause.UsedDeviceId, Is.EqualTo(_gamepad));
            Assert.That(pause.OnDeviceLost(_gamepad, false), Is.True);
        }

        [Test]
        public void LosingAnotherDeviceKeepsPlaying()
        {
            var pause = new AutoPause(AutoPauseSpec.Default);

            Assert.That(pause.UsedDeviceId, Is.Null);
            Assert.That(pause.OnDeviceLost(_gamepad, false), Is.False);

            pause.NoteUsed(_gamepad);
            pause.NoteUsed(_keyboard);

            Assert.That(pause.UsedDeviceId, Is.EqualTo(_keyboard));
            Assert.That(pause.OnDeviceLost(_gamepad, false), Is.False);
            Assert.That(pause.OnDeviceLost(_keyboard, false), Is.True);
        }

        [Test]
        public void TheLostControllerStaysTheUsedOneUntilAnotherIsUsed()
        {
            var pause = new AutoPause(AutoPauseSpec.Default);
            pause.NoteUsed(_gamepad);

            Assert.That(pause.OnDeviceLost(_gamepad, false), Is.True);
            Assert.That(pause.UsedDeviceId, Is.EqualTo(_gamepad));
            Assert.That(pause.OnDeviceLost(_gamepad, false), Is.True);
        }

        [Test]
        public void AnOpenPauseIsNotOpenedAgain()
        {
            var pause = new AutoPause(AutoPauseSpec.Default);
            pause.NoteUsed(_gamepad);

            Assert.That(pause.OnFocusChanged(false, true), Is.False);
            Assert.That(pause.OnSuspendChanged(true, true), Is.False);
            Assert.That(pause.OnDeviceLost(_gamepad, true), Is.False);
        }

        [Test]
        public void EachCauseCanBeTurnedOffAlone()
        {
            var noFocus = new AutoPause(new AutoPauseSpec(onFocusLost: false));
            var noSuspend = new AutoPause(new AutoPauseSpec(onAppSuspended: false));
            var noController = new AutoPause(new AutoPauseSpec(onControllerLost: false));
            noFocus.NoteUsed(_gamepad);
            noSuspend.NoteUsed(_gamepad);
            noController.NoteUsed(_gamepad);

            Assert.That(noFocus.OnFocusChanged(false, false), Is.False);
            Assert.That(noFocus.OnSuspendChanged(true, false), Is.True);
            Assert.That(noFocus.OnDeviceLost(_gamepad, false), Is.True);

            Assert.That(noSuspend.OnFocusChanged(false, false), Is.True);
            Assert.That(noSuspend.OnSuspendChanged(true, false), Is.False);
            Assert.That(noSuspend.OnDeviceLost(_gamepad, false), Is.True);

            Assert.That(noController.OnFocusChanged(false, false), Is.True);
            Assert.That(noController.OnSuspendChanged(true, false), Is.True);
            Assert.That(noController.OnDeviceLost(_gamepad, false), Is.False);
        }

        [Test]
        public void TheSpecCanBeSwappedWhilePlaying()
        {
            var pause = new AutoPause(AutoPauseSpec.Default);
            var off = new AutoPauseSpec(false, false, false);

            pause.Spec = off;

            Assert.That(pause.Spec, Is.SameAs(off));
            Assert.That(pause.OnFocusChanged(false, false), Is.False);
            Assert.Throws<ArgumentNullException>(() => pause.Spec = null);
            Assert.Throws<ArgumentNullException>(() => new AutoPause(null));
        }

        [TestCase(AutoPauseCause.FocusLost, true, false, false)]
        [TestCase(AutoPauseCause.AppSuspended, false, true, false)]
        [TestCase(AutoPauseCause.ControllerLost, false, false, true)]
        public void TheSpecAnswersForEachCause(AutoPauseCause cause, bool onFocusLost, bool onAppSuspended, bool onControllerLost)
        {
            var spec = new AutoPauseSpec(onFocusLost, onAppSuspended, onControllerLost);

            Assert.That(spec.Pauses(cause), Is.True);
            Assert.That(new AutoPause(spec).ShouldOpen(cause, false), Is.True);
            Assert.That(new AutoPause(spec).ShouldOpen(cause, true), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.Pauses((AutoPauseCause)99));
        }

        [Test]
        public void EveryCausePausesByDefault()
        {
            Assert.That(AutoPauseSpec.Default.OnFocusLost, Is.True);
            Assert.That(AutoPauseSpec.Default.OnAppSuspended, Is.True);
            Assert.That(AutoPauseSpec.Default.OnControllerLost, Is.True);
            Assert.That((int)AutoPauseCause.FocusLost, Is.EqualTo(0));
            Assert.That((int)AutoPauseCause.AppSuspended, Is.EqualTo(1));
            Assert.That((int)AutoPauseCause.ControllerLost, Is.EqualTo(2));
        }
    }
}

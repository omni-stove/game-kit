using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class AutosaveTimerTests
    {
        private const string _combat = "combat";
        private const string _cutscene = "cutscene";
        private const string _falling = "falling";

        private static AutosaveTimer Timer(float intervalSeconds = 100f, float minGapSeconds = 30f)
        {
            return new AutosaveTimer(new AutosaveSpec(intervalSeconds, minGapSeconds, new[] { _combat, _cutscene }));
        }

        [Test]
        public void SavesWhenTheIntervalComes()
        {
            var timer = Timer();

            var early = timer.Tick(99f);
            var due = timer.Tick(1f);

            Assert.That(early.Verdict, Is.EqualTo(AutosaveVerdict.NotDue));
            Assert.That(early.ShouldSave, Is.False);
            Assert.That(due.Verdict, Is.EqualTo(AutosaveVerdict.Save));
            Assert.That(due.ShouldSave, Is.True);
            Assert.That(due.SinceSaveSeconds, Is.EqualTo(100f));
            Assert.That(due.HeldBy, Is.EqualTo(string.Empty));
            Assert.That(timer.SinceSaveSeconds, Is.EqualTo(0f));
        }

        [Test]
        public void TheClockStartsAgainAfterASave()
        {
            var timer = Timer();

            Assert.That(timer.Tick(100f).Verdict, Is.EqualTo(AutosaveVerdict.Save));
            Assert.That(timer.Tick(99f).Verdict, Is.EqualTo(AutosaveVerdict.NotDue));
            Assert.That(timer.Tick(1f).Verdict, Is.EqualTo(AutosaveVerdict.Save));
        }

        [Test]
        public void DoesNotSaveWhileAReasonHoldsAndSavesOnceAllAreReleased()
        {
            var timer = Timer();
            timer.Hold(_combat);
            timer.Hold(_cutscene);

            var bothHeld = timer.Tick(100f);
            timer.Release(_combat);
            var cutsceneHeld = timer.Tick(5f);
            timer.Release(_cutscene);
            var released = timer.Tick(0f);

            Assert.That(bothHeld.Verdict, Is.EqualTo(AutosaveVerdict.Held));
            Assert.That(bothHeld.HeldBy, Is.EqualTo(_combat));
            Assert.That(cutsceneHeld.Verdict, Is.EqualTo(AutosaveVerdict.Held));
            Assert.That(cutsceneHeld.HeldBy, Is.EqualTo(_cutscene));
            Assert.That(released.Verdict, Is.EqualTo(AutosaveVerdict.Save));
            Assert.That(released.SinceSaveSeconds, Is.EqualTo(105f));
        }

        [Test]
        public void TheReasonShownIsTheFirstInTheSpecOrder()
        {
            var timer = Timer();
            timer.Hold(_cutscene);
            timer.Hold(_combat);

            Assert.That(timer.Tick(100f).HeldBy, Is.EqualTo(_combat));
        }

        [Test]
        public void AReasonOutsideTheSpecDoesNotHold()
        {
            var timer = Timer();
            timer.Hold(_falling);

            Assert.That(timer.IsHeld, Is.False);
            Assert.That(timer.Tick(100f).Verdict, Is.EqualTo(AutosaveVerdict.Save));
        }

        [Test]
        public void SwappingTheSpecLetsAReasonAlreadyActiveHold()
        {
            var timer = Timer();
            timer.Hold(_falling);

            timer.Spec = new AutosaveSpec(100f, 30f, new[] { _falling });
            var decision = timer.Tick(100f);

            Assert.That(decision.Verdict, Is.EqualTo(AutosaveVerdict.Held));
            Assert.That(decision.HeldBy, Is.EqualTo(_falling));
        }

        [Test]
        public void SetHeldAndReleaseAllTurnReasonsOff()
        {
            var timer = Timer();

            timer.SetHeld(_combat, true);
            Assert.That(timer.IsHeld, Is.True);
            timer.SetHeld(_combat, false);
            Assert.That(timer.IsHeld, Is.False);

            timer.Hold(_combat);
            timer.Hold(_cutscene);
            timer.ReleaseAll();
            Assert.That(timer.IsHeld, Is.False);
            Assert.That(timer.ActiveReasons.Count, Is.EqualTo(0));
            Assert.That(timer.Tick(100f).Verdict, Is.EqualTo(AutosaveVerdict.Save));
        }

        [Test]
        public void ReasonIdsAreTrimmed()
        {
            var timer = Timer();
            timer.Hold(" combat ");

            Assert.That(timer.Tick(100f).HeldBy, Is.EqualTo(_combat));
            timer.Release("combat ");
            Assert.That(timer.Tick(0f).Verdict, Is.EqualTo(AutosaveVerdict.Save));
        }

        [Test]
        public void ReleasingAReasonNotHeldChangesNothing()
        {
            var timer = Timer();
            timer.Release(_combat);

            Assert.That(timer.Tick(100f).Verdict, Is.EqualTo(AutosaveVerdict.Save));
        }

        [Test]
        public void ARequestNeverSavesSoonerThanTheMinimumGap()
        {
            var timer = Timer();
            timer.Request();

            var first = timer.Tick(10f);
            var second = timer.Tick(19f);
            var atGap = timer.Tick(1f);

            Assert.That(first.Verdict, Is.EqualTo(AutosaveVerdict.TooSoon));
            Assert.That(first.Requested, Is.True);
            Assert.That(second.Verdict, Is.EqualTo(AutosaveVerdict.TooSoon));
            Assert.That(atGap.Verdict, Is.EqualTo(AutosaveVerdict.Save));
            Assert.That(atGap.SinceSaveSeconds, Is.EqualTo(30f));
            Assert.That(timer.IsRequested, Is.False);
        }

        [Test]
        public void AnIntervalShorterThanTheGapWaitsForTheGap()
        {
            var timer = Timer(10f, 30f);

            Assert.That(timer.Tick(10f).Verdict, Is.EqualTo(AutosaveVerdict.TooSoon));
            Assert.That(timer.Tick(19f).Verdict, Is.EqualTo(AutosaveVerdict.TooSoon));
            Assert.That(timer.Tick(1f).Verdict, Is.EqualTo(AutosaveVerdict.Save));
        }

        [Test]
        public void ARequestWaitsForTheReasonsToo()
        {
            var timer = Timer();
            timer.Hold(_combat);
            timer.Request();

            var held = timer.Tick(40f);
            timer.Release(_combat);
            var released = timer.Tick(0f);

            Assert.That(held.Verdict, Is.EqualTo(AutosaveVerdict.Held));
            Assert.That(held.Requested, Is.True);
            Assert.That(released.Verdict, Is.EqualTo(AutosaveVerdict.Save));
            Assert.That(released.SinceSaveSeconds, Is.EqualTo(40f));
        }

        [Test]
        public void AManualSaveRestartsTheClockAndDropsTheRequest()
        {
            var timer = Timer();
            timer.Tick(90f);
            timer.Request();

            timer.NoteSaved();

            Assert.That(timer.SinceSaveSeconds, Is.EqualTo(0f));
            Assert.That(timer.IsRequested, Is.False);
            Assert.That(timer.Tick(10f).Verdict, Is.EqualTo(AutosaveVerdict.NotDue));
            Assert.That(timer.Tick(89f).Verdict, Is.EqualTo(AutosaveVerdict.NotDue));
            Assert.That(timer.Tick(1f).Verdict, Is.EqualTo(AutosaveVerdict.Save));
        }

        [Test]
        public void AZeroIntervalSavesOnlyWhenRequested()
        {
            var timer = Timer(0f, 30f);

            Assert.That(timer.Tick(1000f).Verdict, Is.EqualTo(AutosaveVerdict.NotDue));
            timer.Request();
            Assert.That(timer.Tick(0f).Verdict, Is.EqualTo(AutosaveVerdict.Save));
            Assert.That(timer.Tick(1000f).Verdict, Is.EqualTo(AutosaveVerdict.NotDue));
        }

        [Test]
        public void ChangedIsSetOnlyWhenTheVerdictOrReasonMoves()
        {
            var timer = Timer();

            var first = timer.Tick(1f);
            var same = timer.Tick(1f);
            timer.Hold(_cutscene);
            var held = timer.Tick(98f);
            var stillHeld = timer.Tick(1f);
            timer.Hold(_combat);
            var otherReason = timer.Tick(1f);
            timer.ReleaseAll();
            var saved = timer.Tick(0f);
            var afterSave = timer.Tick(1f);

            Assert.That(first.Changed, Is.True);
            Assert.That(same.Changed, Is.False);
            Assert.That(held.Changed, Is.True);
            Assert.That(stillHeld.Changed, Is.False);
            Assert.That(otherReason.Changed, Is.True);
            Assert.That(otherReason.HeldBy, Is.EqualTo(_combat));
            Assert.That(saved.Changed, Is.True);
            Assert.That(afterSave.Changed, Is.True);
            Assert.That(afterSave.Verdict, Is.EqualTo(AutosaveVerdict.NotDue));
        }

        [Test]
        public void BadInputIsRefused()
        {
            var timer = Timer();

            Assert.Throws<ArgumentNullException>(() => new AutosaveTimer(null));
            Assert.Throws<ArgumentNullException>(() => timer.Spec = null);
            Assert.Throws<ArgumentOutOfRangeException>(() => timer.Tick(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => timer.Tick(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => timer.Tick(float.PositiveInfinity));
            Assert.Throws<ArgumentException>(() => timer.Hold(null));
            Assert.Throws<ArgumentException>(() => timer.Hold(" "));
            Assert.Throws<ArgumentException>(() => timer.Release(string.Empty));
            Assert.That(timer.SinceSaveSeconds, Is.EqualTo(0f));
        }
    }
}

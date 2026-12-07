using System;
using NUnit.Framework;

namespace Arena.Core.Tests
{
    public sealed class LoadoutEditorTests
    {
        [Test]
        public void TheEditorStartsFromTheOwnedLoadoutOnTheFirstSlotWithItsStats()
        {
            var editor = new LoadoutEditor(OwnedParts.Starter, PartCatalog.Default);

            Assert.That(editor.SelectedSlot, Is.EqualTo(PartSlot.Frame));
            Assert.That(editor.Draft, Is.SameAs(OwnedParts.Starter.Loadout));
            Assert.That(editor.HasChanges, Is.False);
            Assert.That(editor.Baseline, Is.SameAs(BodyStats.Default));
            Assert.That(editor.Stats.MaxHealth, Is.EqualTo(RobotStatsComposer.Compose(OwnedParts.Starter.Loadout, PartCatalog.Default).MaxHealth));
        }

        [Test]
        public void APartNotOwnedCannotBeChosen()
        {
            var editor = new LoadoutEditor(OwnedParts.Starter, PartCatalog.Default);
            editor.SelectSlot(PartSlot.Legs);

            Assert.That(editor.CanChoose(PartCatalog.GlideLegsId), Is.False);
            Assert.That(editor.Choose(PartCatalog.GlideLegsId), Is.False);
            Assert.That(editor.Draft.Legs, Is.EqualTo(PartCatalog.SpringLegsId));
            Assert.That(editor.Choices, Has.Count.EqualTo(1));
            Assert.That(editor.Cycle(1), Is.False, "the only owned legs are already on");
            Assert.That(editor.Draft.Legs, Is.EqualTo(PartCatalog.SpringLegsId));
        }

        [Test]
        public void APartOfAnotherSlotOrAnUnknownPartCannotBeChosen()
        {
            var owned = OwnedParts.Starter.WithPart("frame.unknown");
            var editor = new LoadoutEditor(owned, PartCatalog.Default);

            Assert.That(editor.Choose(PartCatalog.SpringLegsId), Is.False);
            Assert.That(editor.Choose("frame.unknown"), Is.False);
            Assert.That(editor.Choose(null), Is.False);
            Assert.That(editor.Draft.Frame, Is.EqualTo(PartCatalog.SturdyFrameId));
        }

        [Test]
        public void CyclingWalksTheOwnedPartsOfTheSlotInCatalogOrderAndWraps()
        {
            var editor = new LoadoutEditor(OwnedParts.Starter, PartCatalog.Default);

            Assert.That(editor.Cycle(1), Is.True);
            Assert.That(editor.Draft.Frame, Is.EqualTo(PartCatalog.NimbleFrameId));
            Assert.That(editor.HasChanges, Is.True);
            Assert.That(editor.Cycle(1), Is.True);
            Assert.That(editor.Draft.Frame, Is.EqualTo(PartCatalog.SturdyFrameId));
            Assert.That(editor.Cycle(-1), Is.True);
            Assert.That(editor.Draft.Frame, Is.EqualTo(PartCatalog.NimbleFrameId));
            Assert.That(editor.Owned.Loadout.Frame, Is.EqualTo(PartCatalog.SturdyFrameId), "nothing is kept until confirmed");
        }

        [TestCase(1, "frame.extra.a")]
        [TestCase(-1, "frame.extra.b")]
        public void CyclingFromAPartNotInTheChoicesStartsAtTheEndTheStepComesFrom(int step, string expected)
        {
            var catalog = new PartCatalog(new[] { new PartSpec(PartSlot.Frame, "frame.extra.a"), new PartSpec(PartSlot.Frame, "frame.extra.b") });
            var owned = OwnedParts.Starter.WithPart("frame.extra.a").WithPart("frame.extra.b");
            var editor = new LoadoutEditor(owned, catalog);

            Assert.That(editor.Cycle(step), Is.True);
            Assert.That(editor.Draft.Frame, Is.EqualTo(expected));
        }

        [Test]
        public void CyclingASlotWithNoOwnedChoicesChangesNothing()
        {
            var catalog = new PartCatalog(new[] { PartCatalog.Default.Find(PartCatalog.SturdyFrameId) });
            var editor = new LoadoutEditor(OwnedParts.Starter, catalog);
            editor.SelectSlot(PartSlot.Legs);

            Assert.That(editor.Choices, Is.Empty);
            Assert.That(editor.Cycle(1), Is.False);
            Assert.That(editor.Cycle(-1), Is.False);
            Assert.That(editor.Draft, Is.SameAs(OwnedParts.Starter.Loadout));
        }

        [Test]
        public void MovingTheSlotWrapsAtBothEnds()
        {
            var editor = new LoadoutEditor(OwnedParts.Starter, PartCatalog.Default);

            editor.MoveSlot(-1);
            Assert.That(editor.SelectedSlot, Is.EqualTo(PartSlot.Pod));
            editor.MoveSlot(1);
            Assert.That(editor.SelectedSlot, Is.EqualTo(PartSlot.Frame));
            editor.MoveSlot(7);
            Assert.That(editor.SelectedSlot, Is.EqualTo(PartSlot.Gun));
            editor.MoveSlot(-8);
            Assert.That(editor.SelectedSlot, Is.EqualTo(PartSlot.Pod));
            Assert.Throws<ArgumentOutOfRangeException>(() => editor.SelectSlot((PartSlot)99));
        }

        [Test]
        public void ConfirmingComposesTheStatsAndKeepsTheLoadout()
        {
            var baseline = new BodyStats(maxHealth: 500);
            var owned = OwnedParts.Starter.WithPart(PartCatalog.GlideLegsId);
            var editor = new LoadoutEditor(owned, PartCatalog.Default, baseline);
            editor.Cycle(1);
            editor.SelectSlot(PartSlot.Legs);
            Assert.That(editor.Choose(PartCatalog.GlideLegsId), Is.True);

            var stats = editor.Confirm();

            var expected = RobotStatsComposer.Compose(
                new Loadout(PartCatalog.NimbleFrameId, PartCatalog.GlideLegsId, PartCatalog.NeedleGunId, PartCatalog.LobBombId, PartCatalog.DrifterPodId),
                PartCatalog.Default,
                baseline);
            Assert.That(stats, Is.SameAs(editor.Stats));
            Assert.That(stats.MaxHealth, Is.EqualTo(expected.MaxHealth));
            Assert.That(stats.MaxHealth, Is.EqualTo(400));
            Assert.That(stats.AirDashCount, Is.EqualTo(expected.AirDashCount));
            Assert.That(editor.Owned.Loadout.Frame, Is.EqualTo(PartCatalog.NimbleFrameId));
            Assert.That(editor.Owned.Loadout.Legs, Is.EqualTo(PartCatalog.GlideLegsId));
            Assert.That(editor.Owned.PartIds, Is.EqualTo(owned.PartIds));
            Assert.That(editor.HasChanges, Is.False);
        }

        [Test]
        public void TheConfirmedLoadoutSavesAndReadsBackTheSame()
        {
            var editor = new LoadoutEditor(OwnedParts.Starter, PartCatalog.Default);
            editor.Cycle(1);
            editor.Confirm();

            var read = OwnedPartsJson.Read(OwnedPartsJson.Write(editor.Owned), "arena-parts", PartCatalog.Default);

            Assert.That(read.Loadout.Frame, Is.EqualTo(PartCatalog.NimbleFrameId));
            Assert.That(read.PartIds, Is.EqualTo(OwnedParts.Starter.PartIds));
        }

        [Test]
        public void RevertingDropsTheChoicesSinceTheLastConfirm()
        {
            var editor = new LoadoutEditor(OwnedParts.Starter, PartCatalog.Default);
            editor.Cycle(1);

            editor.Revert();

            Assert.That(editor.Draft.Frame, Is.EqualTo(PartCatalog.SturdyFrameId));
            Assert.That(editor.HasChanges, Is.False);
        }

        [Test]
        public void ALoadoutWhoseStatsGoOutOfRangeCannotBeConfirmedAndChangesNothing()
        {
            // 体力の基準を軽いフレームの減り分ちょうどにすると、軽いフレームで体力が 0 になって組めない。
            var baseline = new BodyStats(maxHealth: 100);
            var editor = new LoadoutEditor(OwnedParts.Starter, PartCatalog.Default, baseline);
            var before = editor.Stats;
            editor.Cycle(1);

            Assert.That(editor.CanConfirm, Is.False);
            var e = Assert.Throws<LoadoutException>(() => editor.Confirm());
            Assert.That(e.Slot, Is.EqualTo(PartSlot.Frame));
            Assert.That(editor.Stats, Is.SameAs(before));
            Assert.That(editor.Owned.Loadout.Frame, Is.EqualTo(PartCatalog.SturdyFrameId));
        }

        [Test]
        public void AnOwnedLoadoutTheCatalogCannotBuildHasNoStatsUntilConfirmed()
        {
            var catalog = new PartCatalog(new[] { PartCatalog.Default.Find(PartCatalog.SturdyFrameId) });

            var editor = new LoadoutEditor(OwnedParts.Starter, catalog);

            Assert.That(editor.Stats, Is.Null);
            Assert.That(editor.CanConfirm, Is.False);
        }

        [Test]
        public void APartObtainedWhileEditingCanBeChosen()
        {
            var editor = new LoadoutEditor(OwnedParts.Starter, PartCatalog.Default);
            editor.SelectSlot(PartSlot.Legs);

            editor.Acquire(PartCatalog.GlideLegsId);

            Assert.That(editor.Choices, Has.Count.EqualTo(2));
            Assert.That(editor.Cycle(1), Is.True);
            Assert.That(editor.Draft.Legs, Is.EqualTo(PartCatalog.GlideLegsId));
        }

        [Test]
        public void APartNotInTheCatalogCannotBeAcquiredAndTheOwnedPartsStay()
        {
            var editor = new LoadoutEditor(OwnedParts.Starter, PartCatalog.Default);
            var before = editor.Owned;

            Assert.Throws<ArgumentException>(() => editor.Acquire("frame.unknown"));
            Assert.Throws<ArgumentException>(() => editor.Acquire(null));

            Assert.That(editor.Owned, Is.SameAs(before));
            Assert.That(editor.Owned.Owns("frame.unknown"), Is.False);
        }

        [Test]
        public void MissingArgumentsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => new LoadoutEditor(null, PartCatalog.Default));
            Assert.Throws<ArgumentNullException>(() => new LoadoutEditor(OwnedParts.Starter, null));
        }
    }
}

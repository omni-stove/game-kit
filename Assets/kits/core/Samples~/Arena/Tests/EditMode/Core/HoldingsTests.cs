using System;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Samples.Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class HoldingsTests
    {
        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _frames = { Armory.SturdyFrameId, Armory.NimbleFrameId };
        private static readonly string[] _nimble = { Armory.NimbleFrameId };
        private static readonly string[] _sturdy = { Armory.SturdyFrameId };
        private static readonly string[] _nimbleTwice = { Armory.NimbleFrameId, Armory.NimbleFrameId };
        private static readonly string[] _notAnId = { "frame.nimble" };
        private static readonly string[] _nimbleAndGlide = { Armory.NimbleFrameId, Armory.GlideLegsId };

        [Test]
        public void TheStarterEquipsEverySlotAndCarriesTheSpareFrame()
        {
            var starter = Holdings.Starter;

            Assert.That(starter.Carried, Is.EqualTo(_nimble));
            Assert.That(starter.Equipped, Has.Count.EqualTo(5));
            Assert.That(starter.ItemIn(Armory.FrameSlotId), Is.EqualTo(Armory.SturdyFrameId));
            Assert.That(starter.ItemIn(Armory.PodSlotId), Is.EqualTo(Armory.DrifterPodId));
            Assert.That(starter.ItemIn("arm"), Is.Null);
            Assert.That(starter.Owns(Armory.NimbleFrameId), Is.True, "a carried part is owned");
            Assert.That(starter.Owns(Armory.SturdyFrameId), Is.True, "an equipped part is owned");
            Assert.That(starter.Owns(Armory.GlideLegsId), Is.False);
            Assert.That(starter.Owns(null), Is.False);
            Assert.That(Armory.Default.ProblemOf(starter.Equipped, out _), Is.Null);
            Assert.That(Holdings.Empty.Carried, Is.Empty);
            Assert.That(Holdings.Empty.Equipped, Is.Empty);
        }

        [Test]
        public void APartIsOwnedOnceAndASlotIsFilledOnce()
        {
            var frame = new EquippedItem(Armory.FrameSlotId, Armory.SturdyFrameId);

            Assert.Throws<ArgumentException>(() => new Holdings(_nimbleTwice, null));
            Assert.Throws<ArgumentException>(() => new Holdings(_sturdy, new[] { frame }), "carried and equipped at once");
            Assert.Throws<ArgumentException>(() => new Holdings(null, new[] { frame, new EquippedItem(Armory.FrameSlotId, Armory.NimbleFrameId) }));
            Assert.Throws<ArgumentException>(() => new Holdings(null, new[] { frame, new EquippedItem(Armory.LegsSlotId, Armory.SturdyFrameId) }));
            Assert.Throws<ArgumentException>(() => new Holdings(null, new EquippedItem[] { null }));
            Assert.Throws<ArgumentException>(() => new Holdings(_notAnId, null), "parts are kept by their item id");
        }

        [Test]
        public void AddingAPartCarriesItAndAddingItAgainChangesNothing()
        {
            var owned = Holdings.Starter.WithItem(Armory.GlideLegsId);

            Assert.That(owned.Carried, Is.EqualTo(_nimbleAndGlide));
            Assert.That(owned.Equipped, Is.EqualTo(Holdings.Starter.Equipped));
            Assert.That(owned.WithItem(Armory.GlideLegsId), Is.SameAs(owned));
            Assert.That(owned.WithItem(Armory.SturdyFrameId), Is.SameAs(owned), "an equipped part is owned too");
        }

        [Test]
        public void TheChoicesOfASlotAreTheCarriedPartsThatFitAndThePartInIt()
        {
            var starter = Holdings.Starter;

            Assert.That(starter.ChoicesIn(Armory.Default, Armory.FrameSlotId), Is.EqualTo(_frames), "in the order of the parts table");
            Assert.That(starter.ChoicesIn(Armory.Default, Armory.LegsSlotId), Has.Count.EqualTo(1));
            Assert.That(starter.WithItem(Armory.GlideLegsId).ChoicesIn(Armory.Default, Armory.LegsSlotId), Has.Count.EqualTo(2));
            Assert.That(starter.ChoicesIn(Armory.Default, "arm"), Is.Empty);
            Assert.Throws<ArgumentNullException>(() => starter.ChoicesIn(null, Armory.FrameSlotId));
        }

        [Test]
        public void EquippingSwapsThePartWithTheOneInTheSlot()
        {
            var swapped = Holdings.Starter.Equip(Armory.FrameSlotId, Armory.NimbleFrameId);

            Assert.That(swapped.ItemIn(Armory.FrameSlotId), Is.EqualTo(Armory.NimbleFrameId));
            Assert.That(swapped.Carried, Is.EqualTo(_sturdy));
            Assert.That(swapped.Equipped[0].SlotId, Is.EqualTo(Armory.FrameSlotId), "the slot keeps its place");
            Assert.That(Holdings.Starter.ItemIn(Armory.FrameSlotId), Is.EqualTo(Armory.SturdyFrameId), "the starter itself does not change");
            Assert.That(swapped.Equip(Armory.FrameSlotId, Armory.NimbleFrameId), Is.SameAs(swapped));
            Assert.Throws<ArgumentException>(() => swapped.Equip(Armory.LegsSlotId, Armory.GlideLegsId), "the glide legs are not owned");
        }

        [Test]
        public void EquippingAnEmptySlotTakesThePartOutOfTheCarried()
        {
            var bare = new Holdings(_nimble, null);

            var equipped = bare.Equip(Armory.FrameSlotId, Armory.NimbleFrameId);

            Assert.That(equipped.Carried, Is.Empty);
            Assert.That(equipped.ItemIn(Armory.FrameSlotId), Is.EqualTo(Armory.NimbleFrameId));
        }

        [Test]
        public void CyclingGoesRoundTheChoicesOfTheSlot()
        {
            var starter = Holdings.Starter;

            var next = starter.Cycle(Armory.Default, Armory.FrameSlotId, 1);
            var back = next.Cycle(Armory.Default, Armory.FrameSlotId, 1);

            Assert.That(next.ItemIn(Armory.FrameSlotId), Is.EqualTo(Armory.NimbleFrameId));
            Assert.That(back.ItemIn(Armory.FrameSlotId), Is.EqualTo(Armory.SturdyFrameId), "past the last choice it comes back to the first");
            Assert.That(starter.Cycle(Armory.Default, Armory.FrameSlotId, -1).ItemIn(Armory.FrameSlotId), Is.EqualTo(Armory.NimbleFrameId));
            Assert.That(starter.Cycle(Armory.Default, Armory.LegsSlotId, 1), Is.SameAs(starter), "only one choice");
            Assert.That(starter.Cycle(Armory.Default, "arm", 1), Is.SameAs(starter));
        }

        [Test]
        public void SameAsComparesWhatIsOwnedAndWhereItIs()
        {
            var starter = Holdings.Starter;
            var reordered = new Holdings(starter.Carried, new[]
            {
                new EquippedItem(Armory.PodSlotId, Armory.DrifterPodId),
                new EquippedItem(Armory.BombSlotId, Armory.LobBombId),
                new EquippedItem(Armory.GunSlotId, Armory.NeedleGunId),
                new EquippedItem(Armory.LegsSlotId, Armory.SpringLegsId),
                new EquippedItem(Armory.FrameSlotId, Armory.SturdyFrameId),
            });

            Assert.That(starter.SameAs(reordered), Is.True, "the order of the slots does not matter");
            Assert.That(starter.SameAs(starter.Equip(Armory.FrameSlotId, Armory.NimbleFrameId)), Is.False);
            Assert.That(starter.SameAs(starter.WithItem(Armory.GlideLegsId)), Is.False);
            Assert.That(starter.SameAs(null), Is.False);
        }
    }
}

using System;
using NUnit.Framework;

namespace Arena.Core.Tests
{
    public sealed class OwnedPartsTests
    {
        private static readonly Loadout _bastion = RobotCatalog.Default.Find(RobotCatalog.BastionId).Loadout;

        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _trimmedIds = { "pod.drifter", "frame.sturdy", "legs.spring", "gun.needle", "bomb.lob" };

        [Test]
        public void TheOwnedPartsKeepTheirOrderAndAreFoundTrimmed()
        {
            var owned = new OwnedParts(
                new[] { " pod.drifter ", PartCatalog.SturdyFrameId, PartCatalog.SpringLegsId, PartCatalog.NeedleGunId, PartCatalog.LobBombId },
                _bastion);

            Assert.That(owned.PartIds, Is.EqualTo(_trimmedIds));
            Assert.That(owned.Owns(" frame.sturdy "), Is.True);
            Assert.That(owned.Owns(PartCatalog.GlideLegsId), Is.False);
            Assert.That(owned.Owns(null), Is.False);
        }

        [Test]
        public void AnEmptyOrRepeatedIdIsRefused()
        {
            Assert.Throws<ArgumentException>(() => new OwnedParts(new[] { PartCatalog.SturdyFrameId, " " }, _bastion));
            Assert.Throws<ArgumentException>(() => new OwnedParts(new[] { PartCatalog.SturdyFrameId, PartCatalog.SturdyFrameId }, _bastion));
            Assert.Throws<ArgumentNullException>(() => new OwnedParts(null, _bastion));
            Assert.Throws<ArgumentNullException>(() => new OwnedParts(OwnedParts.Starter.PartIds, null));
        }

        [Test]
        public void ALoadoutWithAPartNotOwnedIsRefusedWithItsSlot()
        {
            var e = Assert.Throws<LoadoutException>(() => OwnedParts.Starter.WithLoadout(_bastion.With(PartSlot.Legs, PartCatalog.GlideLegsId)));

            Assert.That(e.Slot, Is.EqualTo(PartSlot.Legs));
            Assert.That(e.PartId, Is.EqualTo(PartCatalog.GlideLegsId));
        }

        [Test]
        public void ALoadoutWithAnEmptySlotIsRefused()
        {
            var e = Assert.Throws<LoadoutException>(() => OwnedParts.Starter.WithLoadout(_bastion.With(PartSlot.Pod, null)));

            Assert.That(e.Slot, Is.EqualTo(PartSlot.Pod));
        }

        [Test]
        public void APartObtainedIsOwnedOnceAndTheLoadoutStays()
        {
            var more = OwnedParts.Starter.WithPart(PartCatalog.GlideLegsId);

            Assert.That(more.Owns(PartCatalog.GlideLegsId), Is.True);
            Assert.That(more.PartIds[more.PartIds.Count - 1], Is.EqualTo(PartCatalog.GlideLegsId));
            Assert.That(more.Loadout, Is.SameAs(OwnedParts.Starter.Loadout));
            Assert.That(more.WithPart(PartCatalog.GlideLegsId), Is.SameAs(more));
            Assert.That(OwnedParts.Starter.Owns(PartCatalog.GlideLegsId), Is.False);
        }

        [Test]
        public void ThePartsInASlotFollowTheCatalogAndSkipUnknownIds()
        {
            var owned = new OwnedParts(
                new[] { PartCatalog.NimbleFrameId, "frame.unknown", PartCatalog.SturdyFrameId, PartCatalog.SpringLegsId, PartCatalog.NeedleGunId, PartCatalog.LobBombId, PartCatalog.DrifterPodId },
                _bastion);

            var frames = owned.InSlot(PartSlot.Frame, PartCatalog.Default);

            Assert.That(frames, Has.Count.EqualTo(2));
            Assert.That(frames[0].Id, Is.EqualTo(PartCatalog.SturdyFrameId));
            Assert.That(frames[1].Id, Is.EqualTo(PartCatalog.NimbleFrameId));
            Assert.That(owned.InSlot(PartSlot.Legs, PartCatalog.Default), Has.Count.EqualTo(1));
            Assert.Throws<ArgumentNullException>(() => owned.InSlot(PartSlot.Frame, null));
        }
    }
}

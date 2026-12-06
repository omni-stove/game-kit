using System;
using NUnit.Framework;

namespace Arena.Core.Tests
{
    public sealed class NamesTests
    {
        [TestCase(PartSlot.Frame, "frame")]
        [TestCase(PartSlot.Legs, "legs")]
        [TestCase(PartSlot.Gun, "gun")]
        [TestCase(PartSlot.Bomb, "bomb")]
        [TestCase(PartSlot.Pod, "pod")]
        public void EverySlotHasItsJsonName(PartSlot slot, string name)
        {
            Assert.That(PartSlots.NameOf(slot), Is.EqualTo(name));
            Assert.That(PartSlots.FromName(name), Is.EqualTo(slot));
        }

        [TestCase(ShotKind.Straight, "straight")]
        [TestCase(ShotKind.Homing, "homing")]
        [TestCase(ShotKind.Arc, "arc")]
        [TestCase(ShotKind.Placed, "placed")]
        [TestCase(ShotKind.Pod, "pod")]
        public void EveryShotKindHasItsJsonName(ShotKind kind, string name)
        {
            Assert.That(ShotKinds.NameOf(kind), Is.EqualTo(name));
            Assert.That(ShotKinds.FromName(name), Is.EqualTo(kind));
        }

        [Test]
        public void OnlyGunBombAndPodShoot()
        {
            Assert.That(PartSlots.Shoots(PartSlot.Frame), Is.False);
            Assert.That(PartSlots.Shoots(PartSlot.Legs), Is.False);
            Assert.That(PartSlots.Shoots(PartSlot.Gun), Is.True);
            Assert.That(PartSlots.Shoots(PartSlot.Bomb), Is.True);
            Assert.That(PartSlots.Shoots(PartSlot.Pod), Is.True);
        }

        [Test]
        public void UnknownNamesAreRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PartSlots.FromName("arm"));
            Assert.Throws<ArgumentOutOfRangeException>(() => ShotKinds.FromName("laser"));
            Assert.Throws<ArgumentOutOfRangeException>(() => PartSlots.NameOf((PartSlot)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => ShotKinds.NameOf((ShotKind)99));
        }
    }
}

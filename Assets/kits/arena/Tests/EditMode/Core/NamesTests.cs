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
            Assert.Throws<ArgumentOutOfRangeException>(() => PartSlots.NameOf((PartSlot)99));
        }
    }
}

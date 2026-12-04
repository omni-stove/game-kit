using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SaveSlotInfoSlotsTests
    {
        [Test]
        public void AddsTheSuffixToTheBodySlot()
        {
            Assert.That(SaveSlotInfoSlots.Suffix, Is.EqualTo(".info"));
            Assert.That(SaveSlotInfoSlots.For("slot-1"), Is.EqualTo("slot-1.info"));
            Assert.That(SaveSlotInfoSlots.For(CampaignSaveSlots.For("m_01")), Is.EqualTo("campaign-m_01.info"));
        }

        [Test]
        public void ACampaignSlotOfTheLongestMissionIdFits()
        {
            var missionId = new string('a', CampaignLaunch.MaxMissionIdLength);

            Assert.That(SaveSlotInfoSlots.IsValidBodySlot(CampaignSaveSlots.For(missionId)), Is.True);
        }

        [Test]
        public void TheInfoSlotIsNotACampaignSlot()
        {
            var info = SaveSlotInfoSlots.For(CampaignSaveSlots.For("m_01"));

            Assert.That(CampaignSaveSlots.IsSlot(info), Is.False);
        }

        [TestCase("")]
        [TestCase("a.b")]
        [TestCase("..")]
        [TestCase("a/b")]
        [TestCase("a\\b")]
        [TestCase("a:b")]
        [TestCase("a b")]
        [TestCase("スロット")]
        public void RefusesBodySlotsThatAreNotSafeFileNames(string bodySlot)
        {
            Assert.That(SaveSlotInfoSlots.IsValidBodySlot(bodySlot), Is.False);
            Assert.Throws<ArgumentException>(() => SaveSlotInfoSlots.For(bodySlot));
        }

        [Test]
        public void RefusesNullAndTooLongBodySlots()
        {
            Assert.Throws<ArgumentNullException>(() => SaveSlotInfoSlots.For(null));
            Assert.That(SaveSlotInfoSlots.IsValidBodySlot(new string('a', SaveSlotInfoSlots.MaxBodySlotLength)), Is.True);
            Assert.Throws<ArgumentException>(() => SaveSlotInfoSlots.For(new string('a', SaveSlotInfoSlots.MaxBodySlotLength + 1)));
        }

        [Test]
        public void FindsTheBodySlotOfAnInfoSlot()
        {
            Assert.That(SaveSlotInfoSlots.TryGetBodySlot("slot-1.info", out var body), Is.True);
            Assert.That(body, Is.EqualTo("slot-1"));
            Assert.That(SaveSlotInfoSlots.IsInfoSlot("slot-1.info"), Is.True);
        }

        [Test]
        public void NullIsNotAnInfoSlot()
        {
            Assert.That(SaveSlotInfoSlots.TryGetBodySlot(null, out var body), Is.False);
            Assert.That(body, Is.Null);
        }

        [TestCase("slot-1")]
        [TestCase(".info")]
        [TestCase("a.b.info")]
        [TestCase("slot-1.INFO")]
        public void OtherNamesAreNotInfoSlots(string slot)
        {
            Assert.That(SaveSlotInfoSlots.TryGetBodySlot(slot, out var body), Is.False);
            Assert.That(body, Is.Null);
            Assert.That(SaveSlotInfoSlots.IsInfoSlot(slot), Is.False);
        }
    }
}

using System;
using System.Linq;
using Brawler.Core;
using Brawler.Runtime;
using NUnit.Framework;

namespace Brawler.Tests
{
    public sealed class SoundKeysTests
    {
        private const int Player = 0;
        private const int Enemy = 3;

        [TestCase(GameEventKind.SectionLocked, SoundKeys.SectionLocked)]
        [TestCase(GameEventKind.SectionCleared, SoundKeys.SectionCleared)]
        [TestCase(GameEventKind.KnockedDown, SoundKeys.KnockDown)]
        [TestCase(GameEventKind.Defeated, SoundKeys.Defeated)]
        [TestCase(GameEventKind.PropBroken, SoundKeys.PropBroken)]
        [TestCase(GameEventKind.PickedUp, SoundKeys.PickedUp)]
        [TestCase(GameEventKind.LifeLost, SoundKeys.LifeLost)]
        [TestCase(GameEventKind.Won, SoundKeys.Won)]
        [TestCase(GameEventKind.Lost, SoundKeys.Lost)]
        public void EachGameEventPlaysItsOwnKey(GameEventKind kind, string key)
        {
            Assert.That(SoundKeys.For(kind), Is.EqualTo(key));
        }

        [Test]
        public void EveryGameEventHasAKey()
        {
            foreach (GameEventKind kind in Enum.GetValues(typeof(GameEventKind)))
            {
                Assert.That(SoundKeys.All, Has.Member(SoundKeys.For(kind)), kind.ToString());
            }
        }

        [Test]
        public void AHitIsTheHitOrTheHurtByWhoTookIt()
        {
            Assert.That(SoundKeys.For(Strike(BrawlEventKind.Hit, Player, Enemy), Player), Is.EqualTo(SoundKeys.Hit));
            Assert.That(SoundKeys.For(Strike(BrawlEventKind.Hit, Enemy, Player), Player), Is.EqualTo(SoundKeys.PlayerHurt));
        }

        [Test]
        public void GrabsAndSpecialsPlayTheirKeysAndTheRestOfTheFightIsSilent()
        {
            Assert.That(SoundKeys.For(Strike(BrawlEventKind.Grabbed, Player, Enemy), Player), Is.EqualTo(SoundKeys.Grab));
            Assert.That(SoundKeys.For(Strike(BrawlEventKind.SpecialPaid, Player, Fighter.NoOne), Player), Is.EqualTo(SoundKeys.Special));

            // 倒れた・やられたは Game の出来事 (KnockedDown・Defeated) で鳴らすので、ここで鳴らすと 2 度鳴る。
            foreach (var kind in new[] { BrawlEventKind.Down, BrawlEventKind.GotUp, BrawlEventKind.Defeated, BrawlEventKind.SpecialRefused })
            {
                Assert.That(SoundKeys.For(Strike(kind, Player, Enemy), Player), Is.Null, kind.ToString());
            }
        }

        [Test]
        public void TheKeysAreTheNamesOfTheOldClipSlots()
        {
            Assert.That(SoundKeys.All, Is.EqualTo(new[]
            {
                "hit", "playerHurt", "grab", "special", "knockDown", "defeated", "propBroken", "pickedUp", "sectionLocked", "sectionCleared", "lifeLost", "won", "lost",
            }));
            Assert.That(SoundKeys.All, Is.Unique);
            Assert.That(SoundKeys.All.All(k => k.Length > 0 && k.Trim() == k), Is.True);
        }

        private static BrawlEvent Strike(BrawlEventKind kind, int actor, int target)
        {
            return new BrawlEvent(kind, actor, target, "jab1", 4);
        }
    }
}

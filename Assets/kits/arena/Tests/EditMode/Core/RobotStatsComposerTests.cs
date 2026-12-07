using System;
using GameKit.Core;
using NUnit.Framework;

namespace Arena.Core.Tests
{
    public sealed class RobotStatsComposerTests
    {
        private static readonly Loadout _bastion = new Loadout(
            PartCatalog.SturdyFrameId, PartCatalog.SpringLegsId, PartCatalog.NeedleGunId, PartCatalog.LobBombId, PartCatalog.DrifterPodId);

        [Test]
        public void TheFrameChangesHealthWeightAndDownResistance()
        {
            var stats = RobotStatsComposer.Compose(_bastion, PartCatalog.Default);

            Assert.That(stats.MaxHealth, Is.EqualTo(800));
            Assert.That(stats.Weight, Is.EqualTo(1f + 0.4f));
            Assert.That(stats.DownResistance, Is.EqualTo(1.5f));
        }

        [Test]
        public void TheLegsChangeTheMovement()
        {
            var stats = RobotStatsComposer.Compose(_bastion, PartCatalog.Default);

            Assert.That(stats.WalkSpeed, Is.EqualTo(7f));
            Assert.That(stats.JumpCount, Is.EqualTo(3));
            Assert.That(stats.JumpPower, Is.EqualTo(12f));
            Assert.That(stats.AirDashSpeed, Is.EqualTo(16f));
            Assert.That(stats.AirDashCount, Is.EqualTo(1));
            Assert.That(stats.LandingLagSeconds, Is.EqualTo(0.3f + 0.1f));
        }

        [Test]
        public void TheOtherFrameAndLegsGiveTheOtherRobot()
        {
            var loadout = _bastion.With(PartSlot.Frame, PartCatalog.NimbleFrameId).With(PartSlot.Legs, PartCatalog.GlideLegsId);

            var stats = RobotStatsComposer.Compose(loadout, PartCatalog.Default);

            Assert.That(stats.MaxHealth, Is.EqualTo(500));
            Assert.That(stats.Weight, Is.EqualTo(0.75f));
            Assert.That(stats.DownResistance, Is.EqualTo(0.75f));
            Assert.That(stats.WalkSpeed, Is.EqualTo(9f));
            Assert.That(stats.JumpCount, Is.EqualTo(2));
            Assert.That(stats.JumpPower, Is.EqualTo(8f));
            Assert.That(stats.AirDashSpeed, Is.EqualTo(20f));
            Assert.That(stats.AirDashCount, Is.EqualTo(2));
            Assert.That(stats.LandingLagSeconds, Is.EqualTo(0.3f));
        }

        [Test]
        public void TheShotsComeFromTheirSlots()
        {
            var stats = RobotStatsComposer.Compose(_bastion, PartCatalog.Default);

            Assert.That(stats.Gun, Is.SameAs(PartCatalog.Default.Find(PartCatalog.NeedleGunId).Shot));
            Assert.That(stats.Bomb, Is.SameAs(PartCatalog.Default.Find(PartCatalog.LobBombId).Shot));
            Assert.That(stats.Pod, Is.SameAs(PartCatalog.Default.Find(PartCatalog.DrifterPodId).Shot));
            Assert.That(stats.ShotOf(PartSlot.Gun), Is.SameAs(stats.Gun));
            Assert.That(stats.ShotOf(PartSlot.Bomb), Is.SameAs(stats.Bomb));
            Assert.That(stats.ShotOf(PartSlot.Pod), Is.SameAs(stats.Pod));
            Assert.Throws<ArgumentOutOfRangeException>(() => stats.ShotOf(PartSlot.Frame));
        }

        [Test]
        public void TheBaselineIsWhatThePartsChange()
        {
            var baseline = new BodyStats(maxHealth: 100, weight: 2f, downResistance: 2f, walkSpeed: 5f, jumpCount: 1, jumpPower: 6f, airDashSpeed: 10f, airDashCount: 0, landingLagSeconds: 0.5f);

            var stats = RobotStatsComposer.Compose(_bastion, PartCatalog.Default, baseline);

            Assert.That(stats.MaxHealth, Is.EqualTo(300));
            Assert.That(stats.Weight, Is.EqualTo(2f + 0.4f));
            Assert.That(stats.DownResistance, Is.EqualTo(2.5f));
            Assert.That(stats.WalkSpeed, Is.EqualTo(4f));
            Assert.That(stats.JumpCount, Is.EqualTo(2));
            Assert.That(stats.JumpPower, Is.EqualTo(8f));
            Assert.That(stats.AirDashSpeed, Is.EqualTo(10f));
            Assert.That(stats.AirDashCount, Is.Zero);
            Assert.That(stats.LandingLagSeconds, Is.EqualTo(0.5f + 0.1f));
        }

        [Test]
        public void TheSameLoadoutGivesTheSameStats()
        {
            var first = RobotStatsComposer.Compose(_bastion, PartCatalog.Default);
            var second = RobotStatsComposer.Compose(_bastion, PartCatalog.Default);

            Assert.That(second, Is.Not.SameAs(first));
            Assert.That(second.MaxHealth, Is.EqualTo(first.MaxHealth));
            Assert.That(second.WalkSpeed, Is.EqualTo(first.WalkSpeed));
        }

        [TestCase(PartSlot.Frame)]
        [TestCase(PartSlot.Legs)]
        [TestCase(PartSlot.Gun)]
        [TestCase(PartSlot.Bomb)]
        [TestCase(PartSlot.Pod)]
        public void AnEmptySlotIsRefused(PartSlot slot)
        {
            var e = Assert.Throws<LoadoutException>(() => RobotStatsComposer.Compose(_bastion.With(slot, null), PartCatalog.Default));

            Assert.That(e.Slot, Is.EqualTo(slot));
            Assert.That(e.PartId, Is.Empty);
            Assert.That(e.Message, Is.EqualTo("the " + PartSlots.NameOf(slot) + " slot has no part"));
        }

        [Test]
        public void AnUnknownIdIsRefused()
        {
            var e = Assert.Throws<LoadoutException>(() => RobotStatsComposer.Compose(_bastion.With(PartSlot.Gun, "gun.none"), PartCatalog.Default));

            Assert.That(e.Slot, Is.EqualTo(PartSlot.Gun));
            Assert.That(e.PartId, Is.EqualTo("gun.none"));
            Assert.That(e.Message, Is.EqualTo("no part with id 'gun.none' for the gun slot"));
        }

        [Test]
        public void APartInAnotherSlotIsRefused()
        {
            var e = Assert.Throws<LoadoutException>(
                () => RobotStatsComposer.Compose(_bastion.With(PartSlot.Legs, PartCatalog.SturdyFrameId), PartCatalog.Default));

            Assert.That(e.Slot, Is.EqualTo(PartSlot.Legs));
            Assert.That(e.PartId, Is.EqualTo(PartCatalog.SturdyFrameId));
            Assert.That(e.Message, Is.EqualTo("part 'frame.sturdy' is a frame part and cannot go in the legs slot"));
        }

        [Test]
        public void AFrameThatTakesAllTheHealthIsRefused()
        {
            var catalog = new PartCatalog(new[]
            {
                new PartSpec(PartSlot.Frame, "frame.glass", modifiers: new StatModifiers(maxHealth: -BodyStats.DefaultMaxHealth)),
                PartCatalog.Default.Find(PartCatalog.SpringLegsId),
                PartCatalog.Default.Find(PartCatalog.NeedleGunId),
                PartCatalog.Default.Find(PartCatalog.LobBombId),
                PartCatalog.Default.Find(PartCatalog.DrifterPodId),
            });

            var e = Assert.Throws<LoadoutException>(() => RobotStatsComposer.Compose(_bastion.With(PartSlot.Frame, "frame.glass"), catalog));

            Assert.That(e.Slot, Is.EqualTo(PartSlot.Frame));
            Assert.That(e.PartId, Is.EqualTo("frame.glass"));
            Assert.That(e.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void LegsThatTakeAwayMoreJumpsThanThereAreAreRefused()
        {
            var catalog = new PartCatalog(new[]
            {
                PartCatalog.Default.Find(PartCatalog.SturdyFrameId),
                new PartSpec(PartSlot.Legs, "legs.lead", modifiers: new StatModifiers(jumpCount: -3)),
                PartCatalog.Default.Find(PartCatalog.NeedleGunId),
                PartCatalog.Default.Find(PartCatalog.LobBombId),
                PartCatalog.Default.Find(PartCatalog.DrifterPodId),
            });

            var e = Assert.Throws<LoadoutException>(() => RobotStatsComposer.Compose(_bastion.With(PartSlot.Legs, "legs.lead"), catalog));

            Assert.That(e.Slot, Is.EqualTo(PartSlot.Legs));
            Assert.That(e.PartId, Is.EqualTo("legs.lead"));
        }

        [Test]
        public void MissingArgumentsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => RobotStatsComposer.Compose(null, PartCatalog.Default));
            Assert.Throws<ArgumentNullException>(() => RobotStatsComposer.Compose(_bastion, null));
            Assert.Throws<ArgumentNullException>(() => RobotStatsComposer.Compose(_bastion, PartCatalog.Default, null));
        }

        [Test]
        public void APartCannotChangeTheStatsOfAnotherSlot()
        {
            Assert.Throws<ArgumentException>(() => new PartSpec(PartSlot.Frame, "f", modifiers: new StatModifiers(walkSpeed: 1f)));
            Assert.Throws<ArgumentException>(() => new PartSpec(PartSlot.Legs, "l", modifiers: new StatModifiers(weight: 1f)));
            Assert.Throws<ArgumentException>(
                () => new PartSpec(PartSlot.Gun, "g", modifiers: new StatModifiers(maxHealth: 1), shot: new ShotPatternSpec(ShotKind.Straight)));
        }

        [Test]
        public void ALoadoutKeepsTheIdOfEachSlot()
        {
            Assert.That(_bastion.IdOf(PartSlot.Frame), Is.EqualTo(PartCatalog.SturdyFrameId));
            Assert.That(_bastion.IdOf(PartSlot.Legs), Is.EqualTo(PartCatalog.SpringLegsId));
            Assert.That(_bastion.IdOf(PartSlot.Gun), Is.EqualTo(PartCatalog.NeedleGunId));
            Assert.That(_bastion.IdOf(PartSlot.Bomb), Is.EqualTo(PartCatalog.LobBombId));
            Assert.That(_bastion.IdOf(PartSlot.Pod), Is.EqualTo(PartCatalog.DrifterPodId));
            Assert.That(new Loadout(frame: "  frame.sturdy ").Frame, Is.EqualTo(PartCatalog.SturdyFrameId));
            Assert.That(new Loadout().Gun, Is.Empty);
        }
    }
}

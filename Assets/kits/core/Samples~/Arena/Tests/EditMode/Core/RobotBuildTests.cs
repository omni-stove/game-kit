using System;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Samples.Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class RobotBuildTests
    {
        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _frameSlot = { Armory.FrameSlotId };

        [Test]
        public void TheBuildAddsTheModifiersOfEveryPartToTheBaseStats()
        {
            var build = new RobotBuild(Armory.Default, ArenaStats.DefaultBaseStats, Holdings.Starter.Equipped);

            Assert.That(build.MaxHealth, Is.EqualTo(800), "600 and the sturdy frame's 200");
            Assert.That(build.DownResistance, Is.EqualTo(1.5f));
            Assert.That(build.Value(ArenaStats.Weight), Is.EqualTo(1.4f).Within(1e-5f));
            Assert.That(build.Value(ArenaStats.WalkSpeed), Is.EqualTo(7f), "8 and the spring legs' -1");
            Assert.That(build.Value(ArenaStats.JumpCount), Is.EqualTo(3f));
            Assert.That(build.FireSlotCount, Is.EqualTo(3));
            Assert.That(build.ShotAt(0), Is.SameAs(Armory.Default.ShotOf(Armory.NeedleGunId)));
            Assert.That(build.ShotIn(Armory.BombSlotId), Is.SameAs(Armory.Default.ShotOf(Armory.LobBombId)));
            Assert.That(build.ShotIn(Armory.FrameSlotId), Is.Null, "the frame does not shoot");
            Assert.That(build.ItemIn(Armory.LegsSlotId), Is.EqualTo(Armory.SpringLegsId));
            Assert.That(build.Armory, Is.SameAs(Armory.Default));
            Assert.Throws<ArgumentOutOfRangeException>(() => build.ShotAt(3));
            Assert.Throws<ArgumentOutOfRangeException>(() => build.ShotAt(-1));
        }

        [Test]
        public void TheEquippedListIsKeptInTheOrderOfTheSlots()
        {
            var build = new RobotBuild(Armory.Default, ArenaStats.DefaultBaseStats, new[]
            {
                new EquippedItem(Armory.PodSlotId, Armory.DrifterPodId),
                new EquippedItem(Armory.FrameSlotId, Armory.NimbleFrameId),
            });

            Assert.That(build.Equipped, Has.Count.EqualTo(2));
            Assert.That(build.Equipped[0].SlotId, Is.EqualTo(Armory.FrameSlotId));
            Assert.That(build.Equipped[1].SlotId, Is.EqualTo(Armory.PodSlotId));
            Assert.That(build.ShotAt(0), Is.Null, "the gun slot is empty");
        }

        [Test]
        public void EverySheetIsNewAndHoldsTheModifiers()
        {
            var build = new RobotBuild(Armory.Default, ArenaStats.DefaultBaseStats, Holdings.Starter.Equipped);

            var first = build.CreateSheet();
            var second = build.CreateSheet();
            first.Apply(new StatModifier(ArenaStats.MaxHealth, "test", StatModifierKind.Flat, 100f));

            Assert.That(first, Is.Not.SameAs(second));
            Assert.That(second.Value(ArenaStats.MaxHealth), Is.EqualTo(800f));
            Assert.That(build.MaxHealth, Is.EqualTo(800), "a change on a robot's sheet does not reach the build");
        }

        [Test]
        public void AModifierCannotTakeTheHealthBelowOne()
        {
            var weak = new TestArmory.Part(
                new ItemSpec("3c9a8e51-2b7d-4f06-a1e4-7d5b0c2f9a62"),
                new EquipmentItemSpec("3c9a8e51-2b7d-4f06-a1e4-7d5b0c2f9a62", _frameSlot, new[] { new EquipmentModifierSpec(ArenaStats.MaxHealth, StatModifierKind.Multiply, 0f) }));
            var armory = TestArmory.WithExtra(null, new[] { weak });

            var build = new RobotBuild(armory, ArenaStats.DefaultBaseStats, new[] { new EquippedItem(Armory.FrameSlotId, weak.Item.Id) });

            Assert.That(build.MaxHealth, Is.EqualTo(1));
            Assert.That(build.DownResistance, Is.EqualTo(ArenaStats.DefaultDownResistance));
        }

        [Test]
        public void ABuildThatCannotBeMadeIsRefused()
        {
            var unknownStat = new StatSheetSpec(stats: new[] { new StatSpec(ArenaStats.WalkSpeed, 8f) });

            Assert.Throws<ArgumentNullException>(() => new RobotBuild(null, ArenaStats.DefaultBaseStats, Holdings.Starter.Equipped));
            Assert.Throws<ArgumentNullException>(() => new RobotBuild(Armory.Default, null, Holdings.Starter.Equipped));
            Assert.Throws<ArgumentNullException>(() => new RobotBuild(Armory.Default, ArenaStats.DefaultBaseStats, null));
            Assert.Throws<ArgumentException>(() => new RobotBuild(Armory.Default, ArenaStats.DefaultBaseStats, new[] { new EquippedItem(Armory.LegsSlotId, Armory.NimbleFrameId) }));
            Assert.Throws<ArgumentException>(() => new RobotBuild(Armory.Default, unknownStat, Holdings.Starter.Equipped), "the frames change a stat the base stats lack");
        }
    }
}

using System.IO;
using NUnit.Framework;

namespace Arena.Core.Tests
{
    // キットの Resources/Arena の JSON が読めて、コードの既定値と同じ中身かを確かめる。既定値はコードにだけ置き、JSON はその写しとして
    // ゲームが書き換える元にするので、両者がずれると「JSON を消したら動きが変わる」ことになるため。
    public sealed class ShippedDataTests
    {
        [Test]
        public void TheShippedTuningMatchesTheDefaults()
        {
            var spec = SpecJson.Parse(File.ReadAllText(PathOf("tuning.json")), "tuning.json");
            var expected = Spec.Default;

            Assert.That(spec.Gravity, Is.EqualTo(expected.Gravity));
            Assert.That(spec.LockOn.LockOnSeconds, Is.EqualTo(expected.LockOn.LockOnSeconds));
            Assert.That(spec.LockOn.ConeDegrees, Is.EqualTo(expected.LockOn.ConeDegrees));
            Assert.That(spec.LockOn.Range, Is.EqualTo(expected.LockOn.Range));
            Assert.That(spec.CameraDistance, Is.EqualTo(expected.CameraDistance));
            Assert.That(spec.CameraHeight, Is.EqualTo(expected.CameraHeight));
            Assert.That(spec.DownMax, Is.EqualTo(expected.DownMax));
            Assert.That(spec.DownDecayPerSecond, Is.EqualTo(expected.DownDecayPerSecond));
            Assert.That(spec.DownedSeconds, Is.EqualTo(expected.DownedSeconds));
            Assert.That(spec.GetUpInvulnerableSeconds, Is.EqualTo(expected.GetUpInvulnerableSeconds));
            Assert.That(spec.TimeLimitSeconds, Is.EqualTo(expected.TimeLimitSeconds));
            AssertSameBody(spec.BaseStats, expected.BaseStats, "baseStats");
            Assert.That(spec.RobotRadius, Is.EqualTo(expected.RobotRadius));
            Assert.That(spec.RobotHeight, Is.EqualTo(expected.RobotHeight));
            Assert.That(spec.AirDashSeconds, Is.EqualTo(expected.AirDashSeconds));
        }

        [Test]
        public void TheShippedPartsMatchTheDefaults()
        {
            var catalog = PartsJson.Parse(File.ReadAllText(PathOf("parts.json")), "parts.json");
            var expected = PartCatalog.Default;

            Assert.That(catalog, Is.Not.SameAs(expected), "the file was read, not replaced by the defaults");
            Assert.That(catalog.Parts, Has.Count.EqualTo(expected.Parts.Count));
            for (var i = 0; i < expected.Parts.Count; i++)
            {
                var part = catalog.Parts[i];
                var want = expected.Parts[i];
                Assert.That(part.Slot, Is.EqualTo(want.Slot), want.Id);
                Assert.That(part.Id, Is.EqualTo(want.Id));
                Assert.That(part.NameKey, Is.EqualTo(want.NameKey), want.Id);
                Assert.That(part.VisualId, Is.EqualTo(want.VisualId), want.Id);
                AssertSameModifiers(part.Modifiers, want.Modifiers, want.Id);
                AssertSameShot(part.Shot, want.Shot, want.Id);
            }
        }

        [Test]
        public void TheShippedRobotsMatchTheDefaultsAndCanBeBuilt()
        {
            var parts = PartsJson.Parse(File.ReadAllText(PathOf("parts.json")), "parts.json");
            var catalog = RobotsJson.Parse(File.ReadAllText(PathOf("robots.json")), "robots.json", parts);
            var expected = RobotCatalog.Default;

            Assert.That(catalog.Robots, Has.Count.EqualTo(expected.Robots.Count));
            for (var i = 0; i < expected.Robots.Count; i++)
            {
                var robot = catalog.Robots[i];
                var want = expected.Robots[i];
                Assert.That(robot.Id, Is.EqualTo(want.Id));
                Assert.That(robot.NameKey, Is.EqualTo(want.NameKey), want.Id);
                foreach (var slot in PartSlots.All)
                {
                    Assert.That(robot.Loadout.IdOf(slot), Is.EqualTo(want.Loadout.IdOf(slot)), want.Id + " " + slot);
                }

                Assert.DoesNotThrow(() => RobotStatsComposer.Compose(robot.Loadout, parts), want.Id);
            }
        }

        [Test]
        public void TheShippedStarterMatchesTheDefaultsAndCanBeBuilt()
        {
            var parts = PartsJson.Parse(File.ReadAllText(PathOf("parts.json")), "parts.json");
            var starter = OwnedPartsJson.ParseStarter(File.ReadAllText(PathOf("starter.json")), "starter.json", parts);
            var expected = OwnedParts.Starter;

            Assert.That(starter.PartIds, Is.EqualTo(expected.PartIds));
            foreach (var slot in PartSlots.All)
            {
                Assert.That(starter.Loadout.IdOf(slot), Is.EqualTo(expected.Loadout.IdOf(slot)), slot.ToString());
            }

            Assert.DoesNotThrow(() => RobotStatsComposer.Compose(starter.Loadout, parts));
            Assert.That(starter.Owns(PartCatalog.GlideLegsId), Is.False, "a part is left to obtain, so the screen shows a part the player cannot pick");
        }

        [Test]
        public void TheShippedDataHoldsTwoFramesAndLegsAndOneOfEachShooterAndTwoRobots()
        {
            var parts = PartsJson.Parse(File.ReadAllText(PathOf("parts.json")), "parts.json");
            var robots = RobotsJson.Parse(File.ReadAllText(PathOf("robots.json")), "robots.json", parts);

            Assert.That(parts.InSlot(PartSlot.Frame), Has.Count.EqualTo(2));
            Assert.That(parts.InSlot(PartSlot.Legs), Has.Count.EqualTo(2));
            Assert.That(parts.InSlot(PartSlot.Gun), Has.Count.EqualTo(1));
            Assert.That(parts.InSlot(PartSlot.Bomb), Has.Count.EqualTo(1));
            Assert.That(parts.InSlot(PartSlot.Pod), Has.Count.EqualTo(1));
            Assert.That(robots.Robots, Has.Count.EqualTo(2));
        }

        private static void AssertSameBody(BodyStats actual, BodyStats expected, string owner)
        {
            Assert.That(actual.MaxHealth, Is.EqualTo(expected.MaxHealth), owner);
            Assert.That(actual.Weight, Is.EqualTo(expected.Weight), owner);
            Assert.That(actual.DownResistance, Is.EqualTo(expected.DownResistance), owner);
            Assert.That(actual.WalkSpeed, Is.EqualTo(expected.WalkSpeed), owner);
            Assert.That(actual.JumpCount, Is.EqualTo(expected.JumpCount), owner);
            Assert.That(actual.JumpPower, Is.EqualTo(expected.JumpPower), owner);
            Assert.That(actual.AirDashSpeed, Is.EqualTo(expected.AirDashSpeed), owner);
            Assert.That(actual.AirDashCount, Is.EqualTo(expected.AirDashCount), owner);
            Assert.That(actual.LandingLagSeconds, Is.EqualTo(expected.LandingLagSeconds), owner);
        }

        private static void AssertSameModifiers(StatModifiers actual, StatModifiers expected, string owner)
        {
            Assert.That(actual.MaxHealth, Is.EqualTo(expected.MaxHealth), owner);
            Assert.That(actual.Weight, Is.EqualTo(expected.Weight), owner);
            Assert.That(actual.DownResistance, Is.EqualTo(expected.DownResistance), owner);
            Assert.That(actual.WalkSpeed, Is.EqualTo(expected.WalkSpeed), owner);
            Assert.That(actual.JumpCount, Is.EqualTo(expected.JumpCount), owner);
            Assert.That(actual.JumpPower, Is.EqualTo(expected.JumpPower), owner);
            Assert.That(actual.AirDashSpeed, Is.EqualTo(expected.AirDashSpeed), owner);
            Assert.That(actual.AirDashCount, Is.EqualTo(expected.AirDashCount), owner);
            Assert.That(actual.LandingLagSeconds, Is.EqualTo(expected.LandingLagSeconds), owner);
        }

        private static void AssertSameShot(ShotPatternSpec actual, ShotPatternSpec expected, string owner)
        {
            if (expected == null)
            {
                Assert.That(actual, Is.Null, owner);
                return;
            }

            Assert.That(actual, Is.Not.Null, owner);
            Assert.That(actual.Kind, Is.EqualTo(expected.Kind), owner);
            Assert.That(actual.Count, Is.EqualTo(expected.Count), owner);
            Assert.That(actual.Spread, Is.EqualTo(expected.Spread), owner);
            Assert.That(actual.Speed, Is.EqualTo(expected.Speed), owner);
            Assert.That(actual.TurnRate, Is.EqualTo(expected.TurnRate), owner);
            Assert.That(actual.Gravity, Is.EqualTo(expected.Gravity), owner);
            Assert.That(actual.Delay, Is.EqualTo(expected.Delay), owner);
            Assert.That(actual.Lifetime, Is.EqualTo(expected.Lifetime), owner);
            Assert.That(actual.Damage, Is.EqualTo(expected.Damage), owner);
            Assert.That(actual.DownPower, Is.EqualTo(expected.DownPower), owner);
            Assert.That(actual.Cooldown, Is.EqualTo(expected.Cooldown), owner);
        }

        // Unity はプロジェクトのルートで、dotnet は bin の下で走らせるので、両方から上へ探す。
        private static string PathOf(string file)
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "arena", "Resources", "Arena", file);
                    if (File.Exists(path))
                    {
                        return path;
                    }
                }
            }

            Assert.Ignore("Assets/kits/arena exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}

using GameKit.Core;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Samples.Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SpecJsonTests
    {
        private const string _source = "tuning.json";

        // 機体が読む 8 つのステータスを書いた baseStats。{0} に足すステータスを差し込む。
        private const string _requiredStats =
            "{ \"id\": \"maxHealth\", \"baseValue\": 500, \"min\": 1 }, { \"id\": \"downResistance\", \"baseValue\": 1.5, \"min\": 0.1 }, "
            + "{ \"id\": \"walkSpeed\", \"baseValue\": 6 }, { \"id\": \"jumpCount\", \"baseValue\": 3 }, { \"id\": \"jumpPower\", \"baseValue\": 12 }, "
            + "{ \"id\": \"airDashSpeed\", \"baseValue\": 20 }, { \"id\": \"airDashCount\", \"baseValue\": 2 }, { \"id\": \"landingLagSeconds\", \"baseValue\": 0.2 }";

        [Test]
        public void EveryItemWrittenIsRead()
        {
            var spec = SpecJson.Parse(
                "{ \"gravity\": 30, \"lockOn\": { \"lockOnSeconds\": 0.5, \"coneDegrees\": 45, \"range\": 50 }, "
                + "\"cameraDistance\": 9, \"cameraHeight\": 4, \"downMax\": 120, \"downDecayPerSecond\": 10, \"downedSeconds\": 2, "
                + "\"getUpInvulnerableSeconds\": 0.5, \"timeLimitSeconds\": 90, "
                + "\"baseStats\": { \"stats\": [ " + _requiredStats + ", { \"id\": \"weight\", \"baseValue\": 2 } ] }, "
                + "\"robotRadius\": 0.75, \"robotHeight\": 2.5, \"airDashSeconds\": 0.25, \"cameraFitMargin\": 0.6, \"friendlyFire\": \"Reflect\" }",
                _source);

            Assert.That(spec.Gravity, Is.EqualTo(30f));
            Assert.That(spec.LockOn.LockOnSeconds, Is.EqualTo(0.5f));
            Assert.That(spec.LockOn.ConeDegrees, Is.EqualTo(45f));
            Assert.That(spec.LockOn.Range, Is.EqualTo(50f));
            Assert.That(spec.CameraDistance, Is.EqualTo(9f));
            Assert.That(spec.CameraHeight, Is.EqualTo(4f));
            Assert.That(spec.DownMax, Is.EqualTo(120f));
            Assert.That(spec.DownDecayPerSecond, Is.EqualTo(10f));
            Assert.That(spec.DownedSeconds, Is.EqualTo(2f));
            Assert.That(spec.GetUpInvulnerableSeconds, Is.EqualTo(0.5f));
            Assert.That(spec.TimeLimitSeconds, Is.EqualTo(90f));
            Assert.That(BaseValue(spec, ArenaStats.MaxHealth), Is.EqualTo(500f));
            Assert.That(spec.BaseStats.Find(ArenaStats.MaxHealth).Min, Is.EqualTo(1f));
            Assert.That(BaseValue(spec, ArenaStats.Weight), Is.EqualTo(2f));
            Assert.That(BaseValue(spec, ArenaStats.DownResistance), Is.EqualTo(1.5f));
            Assert.That(BaseValue(spec, ArenaStats.WalkSpeed), Is.EqualTo(6f));
            Assert.That(BaseValue(spec, ArenaStats.JumpCount), Is.EqualTo(3f));
            Assert.That(BaseValue(spec, ArenaStats.JumpPower), Is.EqualTo(12f));
            Assert.That(BaseValue(spec, ArenaStats.AirDashSpeed), Is.EqualTo(20f));
            Assert.That(BaseValue(spec, ArenaStats.AirDashCount), Is.EqualTo(2f));
            Assert.That(BaseValue(spec, ArenaStats.LandingLagSeconds), Is.EqualTo(0.2f));
            Assert.That(spec.RobotRadius, Is.EqualTo(0.75f));
            Assert.That(spec.RobotHeight, Is.EqualTo(2.5f));
            Assert.That(spec.AirDashSeconds, Is.EqualTo(0.25f));
            Assert.That(spec.CameraFitMargin, Is.EqualTo(0.6f));
            Assert.That(spec.FriendlyFire, Is.EqualTo(FriendlyFire.Reflect));
        }

        [Test]
        public void ItemsLeftOutKeepTheirDefaults()
        {
            var spec = SpecJson.Parse("{}", _source);

            Assert.That(spec.Gravity, Is.EqualTo(Spec.DefaultGravity));
            Assert.That(spec.LockOn, Is.SameAs(Spec.DefaultLockOn));
            Assert.That(spec.CameraDistance, Is.EqualTo(Spec.DefaultCameraDistance));
            Assert.That(spec.CameraHeight, Is.EqualTo(Spec.DefaultCameraHeight));
            Assert.That(spec.DownMax, Is.EqualTo(Spec.DefaultDownMax));
            Assert.That(spec.DownDecayPerSecond, Is.EqualTo(Spec.DefaultDownDecayPerSecond));
            Assert.That(spec.DownedSeconds, Is.EqualTo(Spec.DefaultDownedSeconds));
            Assert.That(spec.GetUpInvulnerableSeconds, Is.EqualTo(Spec.DefaultGetUpInvulnerableSeconds));
            Assert.That(spec.TimeLimitSeconds, Is.EqualTo(Spec.DefaultTimeLimitSeconds));
            Assert.That(spec.BaseStats, Is.SameAs(ArenaStats.DefaultBaseStats));
            Assert.That(spec.RobotRadius, Is.EqualTo(Spec.DefaultRobotRadius));
            Assert.That(spec.RobotHeight, Is.EqualTo(Spec.DefaultRobotHeight));
            Assert.That(spec.AirDashSeconds, Is.EqualTo(Spec.DefaultAirDashSeconds));
            Assert.That(spec.CameraFitMargin, Is.EqualTo(Spec.DefaultCameraFitMargin));
            Assert.That(spec.FriendlyFire, Is.EqualTo(Spec.DefaultFriendlyFire));
        }

        [Test]
        public void TheDefaultsAreTheValuesInTheCode()
        {
            Assert.That(Spec.Default.Gravity, Is.EqualTo(25f));
            Assert.That(Spec.Default.LockOn.LockOnSeconds, Is.EqualTo(0.2f));
            Assert.That(Spec.Default.LockOn.ConeDegrees, Is.EqualTo(60f));
            Assert.That(Spec.Default.LockOn.Range, Is.EqualTo(80f));
            Assert.That(Spec.Default.CameraDistance, Is.EqualTo(7f));
            Assert.That(Spec.Default.CameraHeight, Is.EqualTo(3f));
            Assert.That(Spec.Default.DownMax, Is.EqualTo(100f));
            Assert.That(Spec.Default.DownDecayPerSecond, Is.EqualTo(25f));
            Assert.That(Spec.Default.DownedSeconds, Is.EqualTo(1.5f));
            Assert.That(Spec.Default.GetUpInvulnerableSeconds, Is.EqualTo(1f));
            Assert.That(Spec.Default.TimeLimitSeconds, Is.EqualTo(180f));
            Assert.That(Spec.Default.RobotRadius, Is.EqualTo(0.5f));
            Assert.That(Spec.Default.RobotHeight, Is.EqualTo(2f));
            Assert.That(Spec.Default.AirDashSeconds, Is.EqualTo(0.4f));
            Assert.That(Spec.Default.CameraFitMargin, Is.EqualTo(0.8f));
            Assert.That(Spec.Default.FriendlyFire, Is.EqualTo(FriendlyFire.Off));
        }

        [Test]
        public void TheDownAndMotionValuesAreHandedToTheCoreSpecs()
        {
            var spec = SpecJson.Parse(
                "{ \"gravity\": 30, \"lockOn\": { \"coneDegrees\": 45 }, \"downMax\": 80, \"downDecayPerSecond\": 10, \"downedSeconds\": 2, "
                + "\"getUpInvulnerableSeconds\": 0.5, \"robotRadius\": 0.75, \"robotHeight\": 2.5, \"airDashSeconds\": 0.25 }",
                _source);

            Assert.That(spec.Down.DownMax, Is.EqualTo(80f));
            Assert.That(spec.Down.DecayPerSecond, Is.EqualTo(10f));
            Assert.That(spec.Down.DownedSeconds, Is.EqualTo(2f));
            Assert.That(spec.Down.GetUpInvulnerableSeconds, Is.EqualTo(0.5f));
            Assert.That(spec.Mover.Gravity, Is.EqualTo(30f));
            Assert.That(spec.Mover.AirDashSeconds, Is.EqualTo(0.25f));
            Assert.That(spec.Mover.Radius, Is.EqualTo(0.75f));
            Assert.That(spec.Mover.Height, Is.EqualTo(2.5f));
            Assert.That(spec.Mover.LockOn, Is.SameAs(spec.LockOn));
            Assert.That(spec.Mover.LockOn.ConeDegrees, Is.EqualTo(45f));
        }

        [Test]
        public void TheDefaultSpecUsesTheCoreDefaults()
        {
            var down = Spec.Default.Down;
            var mover = Spec.Default.Mover;

            Assert.That(down.DownMax, Is.EqualTo(DownMeterSpec.DefaultDownMax));
            Assert.That(down.DecayPerSecond, Is.EqualTo(DownMeterSpec.DefaultDecayPerSecond));
            Assert.That(down.DownedSeconds, Is.EqualTo(DownMeterSpec.DefaultDownedSeconds));
            Assert.That(down.GetUpInvulnerableSeconds, Is.EqualTo(DownMeterSpec.DefaultGetUpInvulnerableSeconds));
            Assert.That(mover.Gravity, Is.EqualTo(AerialMoverSpec.DefaultGravity));
            Assert.That(mover.AirDashSeconds, Is.EqualTo(AerialMoverSpec.DefaultAirDashSeconds));
            Assert.That(mover.Radius, Is.EqualTo(AerialMoverSpec.DefaultRadius));
            Assert.That(mover.Height, Is.EqualTo(AerialMoverSpec.DefaultHeight));
            Assert.That(mover.LockOn, Is.SameAs(AerialMoverSpec.DefaultLockOn));
            Assert.That(mover.WalkSpeedStat, Is.EqualTo(AerialMoverSpec.DefaultWalkSpeedStat));
        }

        [Test]
        public void ALockOnWrittenInPartKeepsTheDefaultForTheRest()
        {
            var spec = SpecJson.Parse("{ \"lockOn\": { \"coneDegrees\": 30 } }", _source);

            Assert.That(spec.LockOn.ConeDegrees, Is.EqualTo(30f));
            Assert.That(spec.LockOn.LockOnSeconds, Is.EqualTo(Spec.DefaultLockOnSeconds));
            Assert.That(spec.LockOn.Range, Is.EqualTo(Spec.DefaultLockOnRange));
        }

        [Test]
        public void TheDefaultBaseStatsHoldEveryStatTheRobotReads()
        {
            Assert.That(ArenaStats.ProblemOf(ArenaStats.DefaultBaseStats), Is.Null);
            Assert.That(BaseValue(Spec.Default, ArenaStats.MaxHealth), Is.EqualTo(600f));
            Assert.That(BaseValue(Spec.Default, ArenaStats.Weight), Is.EqualTo(1f));
            Assert.That(BaseValue(Spec.Default, ArenaStats.DownResistance), Is.EqualTo(1f));
            Assert.That(BaseValue(Spec.Default, ArenaStats.WalkSpeed), Is.EqualTo(8f));
            Assert.That(BaseValue(Spec.Default, ArenaStats.JumpCount), Is.EqualTo(2f));
            Assert.That(BaseValue(Spec.Default, ArenaStats.JumpPower), Is.EqualTo(10f));
            Assert.That(BaseValue(Spec.Default, ArenaStats.AirDashSpeed), Is.EqualTo(16f));
            Assert.That(BaseValue(Spec.Default, ArenaStats.AirDashCount), Is.EqualTo(1f));
            Assert.That(BaseValue(Spec.Default, ArenaStats.LandingLagSeconds), Is.EqualTo(0.3f));
            Assert.That(Spec.Default.Mover.WalkSpeedStat, Is.EqualTo(ArenaStats.WalkSpeed), "the motion reads the robot's sheet with the same ids");
        }

        [Test]
        public void BaseStatsMayAddAStatForThePartsToChange()
        {
            var spec = SpecJson.Parse("{ \"baseStats\": { \"stats\": [ " + _requiredStats + ", { \"id\": \"luck\", \"baseValue\": 3 } ] } }", _source);

            Assert.That(BaseValue(spec, "luck"), Is.EqualTo(3f));
            Assert.That(spec.BaseStats.Find(ArenaStats.Weight), Is.Null, "the weight is not read by the robot, so it may be left out");
        }

        [Test]
        public void TheHealthBarSizeIsReadAndKeepsTheDefaultForTheRest()
        {
            var spec = SpecJson.Parse("{ \"healthBar\": { \"width\": 1.5, \"gap\": 0.6 } }", _source);

            Assert.That(spec.HealthBar.Width, Is.EqualTo(1.5f));
            Assert.That(spec.HealthBar.Gap, Is.EqualTo(0.6f));
            Assert.That(spec.HealthBar.Height, Is.EqualTo(0.12f));
            Assert.That(spec.HealthBar.Depth, Is.EqualTo(0.15f));
            Assert.That(SpecJson.Parse("{}", _source).HealthBar, Is.SameAs(Spec.DefaultHealthBar));
            Assert.That(Spec.Default.HealthBar, Is.SameAs(HealthBarSpec.Default));
            Assert.That(Assert.Throws<TuningJsonException>(() => SpecJson.Parse("{ \"healthBar\": { \"depth\": 0 } }", _source)).Item, Is.EqualTo("healthBar.depth"));
        }

        [TestCase("{ \"cameraHeight\": 0 }")]
        [TestCase("{ \"downDecayPerSecond\": 0 }")]
        [TestCase("{ \"downedSeconds\": 0 }")]
        [TestCase("{ \"getUpInvulnerableSeconds\": 0 }")]
        [TestCase("{ \"lockOn\": { \"lockOnSeconds\": 0, \"coneDegrees\": 90 } }")]
        [TestCase("{ \"baseStats\": { \"stats\": [ " + _requiredStats + " ] } }")]
        [TestCase("{ \"robotRadius\": 1, \"robotHeight\": 2 }")]
        [TestCase("{ \"airDashSeconds\": 0 }")]
        [TestCase("{ \"cameraFitMargin\": 1 }")]
        public void TheEdgesAreAccepted(string json)
        {
            Assert.DoesNotThrow(() => SpecJson.Parse(json, _source));
        }

        [TestCase("{ \"gravity\": 0 }", "gravity")]
        [TestCase("{ \"cameraDistance\": 0 }", "cameraDistance")]
        [TestCase("{ \"cameraHeight\": -0.1 }", "cameraHeight")]
        [TestCase("{ \"downMax\": 0 }", "downMax")]
        [TestCase("{ \"downDecayPerSecond\": -1 }", "downDecayPerSecond")]
        [TestCase("{ \"downedSeconds\": -0.1 }", "downedSeconds")]
        [TestCase("{ \"getUpInvulnerableSeconds\": -0.1 }", "getUpInvulnerableSeconds")]
        [TestCase("{ \"timeLimitSeconds\": 0 }", "timeLimitSeconds")]
        [TestCase("{ \"lockOn\": { \"lockOnSeconds\": -0.1 } }", "lockOn.lockOnSeconds")]
        [TestCase("{ \"lockOn\": { \"coneDegrees\": 0 } }", "lockOn.coneDegrees")]
        [TestCase("{ \"lockOn\": { \"coneDegrees\": 90.5 } }", "lockOn.coneDegrees")]
        [TestCase("{ \"lockOn\": { \"range\": 0 } }", "lockOn.range")]
        [TestCase("{ \"baseStats\": { \"stats\": [ { \"id\": \"walkSpeed\", \"baseValue\": 6 } ] } }", "baseStats")]
        [TestCase("{ \"baseStats\": { \"stats\": [ " + _requiredStats + ", { \"id\": \"maxHealth\" } ] } }", "baseStats.stats")]
        [TestCase("{ \"baseStats\": { \"stats\": [ { \"id\": \"luck\", \"baseValue\": 5, \"max\": 1 } ] } }", "baseStats.stats[0].baseValue")]
        [TestCase("{ \"robotRadius\": 0 }", "robotRadius")]
        [TestCase("{ \"robotHeight\": 0 }", "robotHeight")]
        [TestCase("{ \"robotRadius\": 1, \"robotHeight\": 1.99 }", "robotHeight")]
        [TestCase("{ \"airDashSeconds\": -0.1 }", "airDashSeconds")]
        [TestCase("{ \"cameraFitMargin\": 0 }", "cameraFitMargin")]
        [TestCase("{ \"cameraFitMargin\": 1.01 }", "cameraFitMargin")]
        public void ValuesJustPastTheEdgesNameTheirItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => SpecJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [TestCase("{ \"gravity\": \"25\" }", "gravity")]
        [TestCase("{ \"gravity\": null }", "gravity")]
        [TestCase("{ \"lockOn\": 1 }", "lockOn")]
        [TestCase("{ \"lockOn\": { \"seconds\": 1 } }", "lockOn.seconds")]
        [TestCase("{ \"baseStats\": { \"maxHealth\": 500 } }", "baseStats.maxHealth")]
        [TestCase("{ \"baseStats\": { \"stats\": [ { \"id\": \"maxHealth\", \"baseValue\": \"500\" } ] } }", "baseStats.stats[0].baseValue")]
        [TestCase("{ \"moveSpeed\": 1 }", "moveSpeed")]
        [TestCase("{ \"friendlyFire\": \"Sometimes\" }", "friendlyFire")]
        [TestCase("{ \"gravity\": 25 ", null)]
        [TestCase("[ 25 ]", null)]
        public void JsonThatDoesNotFitNamesTheItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => SpecJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        private static float BaseValue(Spec spec, string statId)
        {
            return spec.BaseStats.Require(statId).BaseValue;
        }
    }
}

using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CameraFeelJsonTests
    {
        private static readonly string[] _expectedItemNames =
        {
            "fovMinSpeed", "fovMaxSpeed", "maxFovBoost", "fovHalfLife",
            "maxRoll", "rollLateralSpeed", "rollTurnRate", "rollHalfLife",
            "maxPunch", "punchFrequency", "punchDamping",
            "bobVertical", "bobLateral", "bobFullSpeed", "bobHalfLife",
        };

        [Test]
        public void TheResourcePathIsTheCameraFeelTuning()
        {
            Assert.That(CameraFeelJson.ResourcePath, Is.EqualTo("Tuning/camera-feel"));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(CameraFeelJson.ItemNames, Is.EqualTo(_expectedItemNames));
        }

        [Test]
        public void ReadsEveryItem()
        {
            var spec = CameraFeelJson.Parse(
                "{\"fovMinSpeed\": 2, \"fovMaxSpeed\": 20, \"maxFovBoost\": 12, \"fovHalfLife\": 0.3,"
                + " \"maxRoll\": 5, \"rollLateralSpeed\": 8, \"rollTurnRate\": 240, \"rollHalfLife\": 0.05,"
                + " \"maxPunch\": 10, \"punchFrequency\": 4, \"punchDamping\": 0.7,"
                + " \"bobVertical\": 0.05, \"bobLateral\": 0.01, \"bobFullSpeed\": 6, \"bobHalfLife\": 0.2}",
                "camera-feel.json");

            Assert.That(spec.FovMinSpeed, Is.EqualTo(2f));
            Assert.That(spec.FovMaxSpeed, Is.EqualTo(20f));
            Assert.That(spec.MaxFovBoost, Is.EqualTo(12f));
            Assert.That(spec.FovHalfLife, Is.EqualTo(0.3f));
            Assert.That(spec.MaxRoll, Is.EqualTo(5f));
            Assert.That(spec.RollLateralSpeed, Is.EqualTo(8f));
            Assert.That(spec.RollTurnRate, Is.EqualTo(240f));
            Assert.That(spec.RollHalfLife, Is.EqualTo(0.05f));
            Assert.That(spec.MaxPunch, Is.EqualTo(10f));
            Assert.That(spec.PunchFrequency, Is.EqualTo(4f));
            Assert.That(spec.PunchDamping, Is.EqualTo(0.7f));
            Assert.That(spec.BobVertical, Is.EqualTo(0.05f));
            Assert.That(spec.BobLateral, Is.EqualTo(0.01f));
            Assert.That(spec.BobFullSpeed, Is.EqualTo(6f));
            Assert.That(spec.BobHalfLife, Is.EqualTo(0.2f));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var empty = CameraFeelJson.Parse("{}", "camera-feel.json");
            var partial = CameraFeelJson.Parse("{\"maxRoll\": 0}", "camera-feel.json");

            Assert.That(empty.FovMinSpeed, Is.EqualTo(4f));
            Assert.That(empty.FovMaxSpeed, Is.EqualTo(12f));
            Assert.That(empty.MaxFovBoost, Is.EqualTo(8f));
            Assert.That(empty.FovHalfLife, Is.EqualTo(0.2f));
            Assert.That(empty.MaxRoll, Is.EqualTo(3f));
            Assert.That(empty.RollLateralSpeed, Is.EqualTo(6f));
            Assert.That(empty.RollTurnRate, Is.EqualTo(180f));
            Assert.That(empty.RollHalfLife, Is.EqualTo(0.1f));
            Assert.That(empty.MaxPunch, Is.EqualTo(6f));
            Assert.That(empty.PunchFrequency, Is.EqualTo(6f));
            Assert.That(empty.PunchDamping, Is.EqualTo(0.45f));
            Assert.That(empty.BobVertical, Is.EqualTo(0.035f));
            Assert.That(empty.BobLateral, Is.EqualTo(0.02f));
            Assert.That(empty.BobFullSpeed, Is.EqualTo(4f));
            Assert.That(empty.BobHalfLife, Is.EqualTo(0.1f));
            Assert.That(partial.MaxRoll, Is.Zero, "zero turns the roll off");
            Assert.That(partial.MaxFovBoost, Is.EqualTo(8f));
        }

        [Test]
        public void TheDefaultSpecHoldsTheDefaultConstants()
        {
            var spec = CameraFeelSpec.Default;

            Assert.That(spec.FovMinSpeed, Is.EqualTo(CameraFeelSpec.DefaultFovMinSpeed));
            Assert.That(spec.FovMaxSpeed, Is.EqualTo(CameraFeelSpec.DefaultFovMaxSpeed));
            Assert.That(spec.MaxFovBoost, Is.EqualTo(CameraFeelSpec.DefaultMaxFovBoost));
            Assert.That(spec.MaxRoll, Is.EqualTo(CameraFeelSpec.DefaultMaxRoll));
            Assert.That(spec.MaxPunch, Is.EqualTo(CameraFeelSpec.DefaultMaxPunch));
            Assert.That(spec.PunchDamping, Is.EqualTo(CameraFeelSpec.DefaultPunchDamping));
            Assert.That(spec.BobVertical, Is.EqualTo(CameraFeelSpec.DefaultBobVertical));
            Assert.That(spec.BobHalfLife, Is.EqualTo(CameraFeelSpec.DefaultBobHalfLife));
        }

        [TestCase("{\"fovMinSpeed\": -1}", "fovMinSpeed")]
        [TestCase("{\"fovMaxSpeed\": 0}", "fovMaxSpeed")]
        [TestCase("{\"fovMinSpeed\": 12, \"fovMaxSpeed\": 12}", "fovMaxSpeed")]
        [TestCase("{\"fovMinSpeed\": 10, \"fovMaxSpeed\": 5}", "fovMaxSpeed")]
        [TestCase("{\"maxFovBoost\": -2}", "maxFovBoost")]
        [TestCase("{\"fovHalfLife\": -0.1}", "fovHalfLife")]
        [TestCase("{\"maxRoll\": 95}", "maxRoll")]
        [TestCase("{\"maxRoll\": -1}", "maxRoll")]
        [TestCase("{\"rollLateralSpeed\": 0}", "rollLateralSpeed")]
        [TestCase("{\"rollTurnRate\": -30}", "rollTurnRate")]
        [TestCase("{\"rollHalfLife\": -1}", "rollHalfLife")]
        [TestCase("{\"maxPunch\": -1}", "maxPunch")]
        [TestCase("{\"punchFrequency\": 0}", "punchFrequency")]
        [TestCase("{\"punchDamping\": 0}", "punchDamping")]
        [TestCase("{\"punchDamping\": 1.5}", "punchDamping")]
        [TestCase("{\"bobVertical\": -0.01}", "bobVertical")]
        [TestCase("{\"bobLateral\": -0.01}", "bobLateral")]
        [TestCase("{\"bobFullSpeed\": 0}", "bobFullSpeed")]
        [TestCase("{\"bobHalfLife\": -0.5}", "bobHalfLife")]
        public void AnOutOfRangeValueNamesItsItem(string json, string item)
        {
            var rejected = Assert.Throws<TuningJsonException>(() => CameraFeelJson.Parse(json, "camera-feel.json"));

            Assert.That(rejected.SourceName, Is.EqualTo("camera-feel.json"));
            Assert.That(rejected.Item, Is.EqualTo(item));
            Assert.That(rejected.Message, Does.StartWith("camera feel JSON 'camera-feel.json' item '" + item + "' is invalid: "));
            Assert.That(rejected.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void AnUnknownItemAWrongTypeOrBrokenJsonIsRejected()
        {
            var unknown = Assert.Throws<TuningJsonException>(() => CameraFeelJson.Parse("{\"maxPitch\": 2}", "camera-feel.json"));
            var wrongType = Assert.Throws<TuningJsonException>(() => CameraFeelJson.Parse("{\"maxRoll\": \"wide\"}", "camera-feel.json"));
            var broken = Assert.Throws<TuningJsonException>(() => CameraFeelJson.Parse("{\"maxRoll\": ", "camera-feel.json"));
            var notObject = Assert.Throws<TuningJsonException>(() => CameraFeelJson.Parse("[1]", "camera-feel.json"));

            Assert.That(unknown.Item, Is.EqualTo("maxPitch"));
            Assert.That(unknown.Message, Does.Contain("bobHalfLife"), "lists the known items");
            Assert.That(wrongType.Item, Is.EqualTo("maxRoll"));
            Assert.That(broken.Item, Is.Null);
            Assert.That(broken.SourceName, Is.EqualTo("camera-feel.json"));
            Assert.That(notObject.Item, Is.Null);
            Assert.That(
                Assert.Throws<TuningJsonException>(() => CameraFeelJson.Parse("{\"x\": 1}", null)).SourceName,
                Is.EqualTo("(unnamed camera feel JSON)"));
            Assert.Throws<ArgumentNullException>(() => CameraFeelJson.Parse(null, "camera-feel.json"));
        }
    }
}

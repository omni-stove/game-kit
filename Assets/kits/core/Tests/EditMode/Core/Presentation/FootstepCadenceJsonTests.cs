using System;
using GameKit.Core.Surfaces;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class FootstepCadenceJsonTests
    {
        private static readonly string[] _expectedItemNames =
        {
            "walkStride", "sprintStride", "crouchStride",
            "walkVolume", "sprintVolume", "crouchVolume",
            "minLandingFallSpeed", "hardLandingFallSpeed", "minLandingVolume",
            "stillSpeed", "teleportDistance", "firstStepProgress", "stopSeconds", "sprintSpeedRatio",
        };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = FootstepCadenceJson.Parse(
                "{\"walkStride\": 2, \"sprintStride\": 3, \"crouchStride\": 1,"
                + " \"walkVolume\": 0.5, \"sprintVolume\": 0.9, \"crouchVolume\": 0.1,"
                + " \"minLandingFallSpeed\": 3, \"hardLandingFallSpeed\": 10, \"minLandingVolume\": 0.4,"
                + " \"stillSpeed\": 0.3, \"teleportDistance\": 8, \"firstStepProgress\": 0.25, \"stopSeconds\": 0.5, \"sprintSpeedRatio\": 1.3}",
                "footstep.json");

            Assert.That(spec.WalkStride, Is.EqualTo(2f));
            Assert.That(spec.SprintStride, Is.EqualTo(3f));
            Assert.That(spec.CrouchStride, Is.EqualTo(1f));
            Assert.That(spec.WalkVolume, Is.EqualTo(0.5f));
            Assert.That(spec.SprintVolume, Is.EqualTo(0.9f));
            Assert.That(spec.CrouchVolume, Is.EqualTo(0.1f));
            Assert.That(spec.MinLandingFallSpeed, Is.EqualTo(3f));
            Assert.That(spec.HardLandingFallSpeed, Is.EqualTo(10f));
            Assert.That(spec.MinLandingVolume, Is.EqualTo(0.4f));
            Assert.That(spec.StillSpeed, Is.EqualTo(0.3f));
            Assert.That(spec.TeleportDistance, Is.EqualTo(8f));
            Assert.That(spec.FirstStepProgress, Is.EqualTo(0.25f));
            Assert.That(spec.StopSeconds, Is.EqualTo(0.5f));
            Assert.That(spec.SprintSpeedRatio, Is.EqualTo(1.3f));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var empty = FootstepCadenceJson.Parse("{}", "footstep.json");
            var partial = FootstepCadenceJson.Parse("{\"crouchStride\": 0.8}", "footstep.json");

            Assert.That(empty.WalkStride, Is.EqualTo(2.2f));
            Assert.That(empty.SprintStride, Is.EqualTo(2.6f));
            Assert.That(empty.CrouchStride, Is.EqualTo(1.5f));
            Assert.That(empty.WalkVolume, Is.EqualTo(0.6f));
            Assert.That(empty.SprintVolume, Is.EqualTo(0.85f));
            Assert.That(empty.CrouchVolume, Is.EqualTo(0.2f));
            Assert.That(empty.MinLandingFallSpeed, Is.EqualTo(2.5f));
            Assert.That(empty.HardLandingFallSpeed, Is.EqualTo(12f));
            Assert.That(empty.MinLandingVolume, Is.EqualTo(0.35f));
            Assert.That(empty.StillSpeed, Is.EqualTo(0.1f));
            Assert.That(empty.TeleportDistance, Is.EqualTo(5f));
            Assert.That(empty.FirstStepProgress, Is.EqualTo(0.5f));
            Assert.That(empty.StopSeconds, Is.EqualTo(0.15f));
            Assert.That(empty.SprintSpeedRatio, Is.EqualTo(1.1f));
            Assert.That(partial.CrouchStride, Is.EqualTo(0.8f));
            Assert.That(partial.WalkStride, Is.EqualTo(2.2f));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(FootstepCadenceJson.ItemNames, Is.EqualTo(_expectedItemNames));
        }

        [Test]
        public void AParsedSpecDrivesTheCadence()
        {
            var cadence = new FootstepCadence(FootstepCadenceJson.Parse("{\"walkStride\": 4}", "footstep.json"));

            Assert.That(cadence.IntervalFor(2f, false, false), Is.EqualTo(2f).Within(1e-5f));
        }

        [Test]
        public void ParsedMovementThresholdsDriveTheCadence()
        {
            var cadence = new FootstepCadence(FootstepCadenceJson.Parse(
                "{\"stillSpeed\": 1, \"teleportDistance\": 2, \"firstStepProgress\": 0.25, \"sprintSpeedRatio\": 2}",
                "footstep.json"));

            Assert.That(cadence.Progress, Is.EqualTo(0.25f));
            Assert.That(cadence.IntervalFor(0.5f, false, false), Is.EqualTo(float.PositiveInfinity));
            Assert.That(cadence.IsSprintingBySpeed(7f, 4f), Is.False);
            Assert.That(cadence.Advance(3f, 0f, 0.5f, true, false, false), Is.EqualTo(FootstepCue.None), "3 m is a teleport past 2 m");
        }

        [Test]
        public void AnOutOfRangeMovementThresholdNamesItsItem()
        {
            Assert.That(
                Assert.Throws<TuningJsonException>(() => FootstepCadenceJson.Parse("{\"stopSeconds\": -1}", "footstep.json")).Item,
                Is.EqualTo("stopSeconds"));
            Assert.That(
                Assert.Throws<TuningJsonException>(() => FootstepCadenceJson.Parse("{\"firstStepProgress\": 2}", "footstep.json")).Item,
                Is.EqualTo("firstStepProgress"));
        }

        [Test]
        public void AnOutOfRangeValueNamesItsItem()
        {
            var stride = Assert.Throws<TuningJsonException>(() => FootstepCadenceJson.Parse("{\"walkStride\": 0}", "footstep.json"));
            var volume = Assert.Throws<TuningJsonException>(() => FootstepCadenceJson.Parse("{\"sprintVolume\": 1.2}", "footstep.json"));
            var landing = Assert.Throws<TuningJsonException>(
                () => FootstepCadenceJson.Parse("{\"minLandingFallSpeed\": 8, \"hardLandingFallSpeed\": 6}", "footstep.json"));

            Assert.That(stride.SourceName, Is.EqualTo("footstep.json"));
            Assert.That(stride.Item, Is.EqualTo("walkStride"));
            Assert.That(stride.Message, Does.StartWith("footstep cadence JSON 'footstep.json' item 'walkStride' is invalid: "));
            Assert.That(stride.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(volume.Item, Is.EqualTo("sprintVolume"));
            Assert.That(landing.Item, Is.EqualTo("hardLandingFallSpeed"));
        }

        [Test]
        public void AnUnknownItemAWrongTypeOrBrokenJsonIsRejected()
        {
            var unknown = Assert.Throws<TuningJsonException>(() => FootstepCadenceJson.Parse("{\"runStride\": 2}", "footstep.json"));
            var wrongType = Assert.Throws<TuningJsonException>(() => FootstepCadenceJson.Parse("{\"walkStride\": \"long\"}", "footstep.json"));
            var broken = Assert.Throws<TuningJsonException>(() => FootstepCadenceJson.Parse("{\"walkStride\": ", "footstep.json"));

            Assert.That(unknown.Item, Is.EqualTo("runStride"));
            Assert.That(unknown.Message, Does.Contain("minLandingVolume"), "lists the known items");
            Assert.That(wrongType.Item, Is.EqualTo("walkStride"));
            Assert.That(broken.Item, Is.Null);
            Assert.That(
                Assert.Throws<TuningJsonException>(() => FootstepCadenceJson.Parse("{\"x\": 1}", null)).SourceName,
                Is.EqualTo("(unnamed footstep cadence JSON)"));
            Assert.Throws<ArgumentNullException>(() => FootstepCadenceJson.Parse(null, "footstep.json"));
        }
    }
}

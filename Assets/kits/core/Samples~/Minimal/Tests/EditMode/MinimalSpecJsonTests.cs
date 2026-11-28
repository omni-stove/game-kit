using System.Linq;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Vector3 = System.Numerics.Vector3;

namespace GameKit.Samples.Minimal.Tests
{
    public sealed class MinimalSpecJsonTests
    {
        [Test]
        public void TheSampleTuningIsInResourcesAndMatchesTheDefaults()
        {
            var tuning = Resources.Load<TextAsset>(MinimalResources.TuningPath);
            Assert.That(tuning, Is.Not.Null, "Resources/" + MinimalResources.TuningPath + ".json");

            var spec = MinimalSpecJson.Parse(tuning.text, tuning.name);

            AssertSame(spec, MinimalSpec.Default);
            Assert.That(spec.TargetPositions, Has.Count.EqualTo(5));
            Assert.That(spec.TargetsToWin, Is.EqualTo(3));
            Assert.That(spec.TimeLimitSeconds, Is.EqualTo(120f));
            Assert.That(spec.PlayerSpawn, Is.EqualTo(new Vector3(0f, 0.05f, -6f)));
            Assert.That(spec.TrophyNameKey, Is.EqualTo("minimal.item.trophy"));
        }

        [Test]
        public void AnEmptyObjectReadsAsTheDefaults()
        {
            AssertSame(MinimalSpecJson.Parse("{}", "empty"), MinimalSpec.Default);
        }

        [Test]
        public void WhatIsWrittenReadsBackTheSame()
        {
            var spec = new MinimalSpec(
                moveSpeed: 7.5f,
                playerSpawn: new Vector3(1f, 0.5f, -2f),
                targetPositions: new[] { new Vector3(0f, 0f, 3f), new Vector3(2.25f, 0f, 4f) },
                targetsToWin: 2,
                timeLimitSeconds: 30f,
                cameraOffset: new Vector3(0f, 4f, -5f));

            AssertSame(MinimalSpecJson.Parse(MinimalSpecJson.Write(spec), "written"), spec);
        }

        [Test]
        public void ReadsTheItemsThatAreWritten()
        {
            var spec = MinimalSpecJson.Parse(
                "{ \"moveSpeed\": 8, \"targetPositions\": [[1, 0, 2], [3, 0, 4]], \"targetsToWin\": 2, \"attackDamage\": 10 }",
                "custom");

            Assert.That(spec.MoveSpeed, Is.EqualTo(8f));
            Assert.That(spec.TargetPositions, Is.EqualTo(new[] { new Vector3(1f, 0f, 2f), new Vector3(3f, 0f, 4f) }));
            Assert.That(spec.TargetsToWin, Is.EqualTo(2));
            Assert.That(spec.AttackDamage, Is.EqualTo(10));
            Assert.That(spec.Gravity, Is.EqualTo(MinimalSpec.DefaultGravity));
        }

        [TestCase("{ \"speed\": 3 }", "speed")]
        [TestCase("{ \"targetsToWin\": 6 }", "targetsToWin")]
        [TestCase("{ \"targetsToWin\": 0 }", "targetsToWin")]
        [TestCase("{ \"moveSpeed\": -1 }", "moveSpeed")]
        [TestCase("{ \"playerHeight\": 0.5 }", "playerHeight")]
        [TestCase("{ \"killHeight\": 1 }", "killHeight")]
        [TestCase("{ \"slopeLimitDegrees\": 120 }", "slopeLimitDegrees")]
        [TestCase("{ \"trophyItemId\": \"6C1D2E3F-4A5B-4C6D-8E7F-90A1B2C3D4E5\" }", "trophyItemId")]
        [TestCase("{ \"targetPositions\": [[0, 0, 1], [0, 0]] }", "targetPositions[1]")]
        [TestCase("{ \"targetPositions\": [] }", "targetPositions")]
        [TestCase("{ \"floorHalfExtents\": [10, 0, 10] }", "floorHalfExtents")]
        [TestCase("{ \"playerSpawn\": [0, 1] }", "playerSpawn")]
        [TestCase("{ \"gravity\": \"down\" }", "gravity")]
        public void NamesTheItemItRefuses(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => MinimalSpecJson.Parse(json, "broken"));

            Assert.That(e.Item, Is.EqualTo(item), e.Message);
            Assert.That(e.SourceName, Does.Contain("broken"));
        }

        [Test]
        public void RefusesTextThatIsNotAnObject()
        {
            Assert.Throws<TuningJsonException>(() => MinimalSpecJson.Parse("[1, 2]", "array"));
            Assert.Throws<TuningJsonException>(() => MinimalSpecJson.Parse("{", "cut"));
            Assert.Throws<System.ArgumentNullException>(() => MinimalSpecJson.Parse(null, "null"));
        }

        [Test]
        public void TheDefaultTargetsSitOnTheFloorAndAwayFromTheSpawn()
        {
            var spec = MinimalSpec.Default;
            foreach (var position in spec.TargetPositions)
            {
                Assert.That(position.Y, Is.EqualTo(0f), "every target stands on the floor top");
                Assert.That(System.Math.Abs(position.X) + spec.TargetHalfExtents.X, Is.LessThan(spec.FloorHalfExtents.X));
                Assert.That(System.Math.Abs(position.Z) + spec.TargetHalfExtents.Z, Is.LessThan(spec.FloorHalfExtents.Z));
                var flat = new System.Numerics.Vector2(position.X - spec.PlayerSpawn.X, position.Z - spec.PlayerSpawn.Z);
                Assert.That(flat.Length(), Is.GreaterThan(spec.AttackRange + spec.PlayerRadius), "no target can be hit from the spawn");
            }

            Assert.That(spec.TargetCenter(1), Is.EqualTo(new Vector3(0f, 0.75f, 6f)));
            Assert.That(spec.FloorCenter, Is.EqualTo(new Vector3(0f, -0.5f, 0f)));
        }

        private static void AssertSame(MinimalSpec actual, MinimalSpec expected)
        {
            Assert.That(actual.PlayerRadius, Is.EqualTo(expected.PlayerRadius));
            Assert.That(actual.PlayerHeight, Is.EqualTo(expected.PlayerHeight));
            Assert.That(actual.MoveSpeed, Is.EqualTo(expected.MoveSpeed));
            Assert.That(actual.JumpSpeed, Is.EqualTo(expected.JumpSpeed));
            Assert.That(actual.Gravity, Is.EqualTo(expected.Gravity));
            Assert.That(actual.PlayerMaxHealth, Is.EqualTo(expected.PlayerMaxHealth));
            Assert.That(actual.PlayerSpawn, Is.EqualTo(expected.PlayerSpawn));
            Assert.That(actual.Mover.SlopeLimitDegrees, Is.EqualTo(expected.Mover.SlopeLimitDegrees));
            Assert.That(actual.Mover.StepOffset, Is.EqualTo(expected.Mover.StepOffset));
            Assert.That(actual.Mover.SkinWidth, Is.EqualTo(expected.Mover.SkinWidth));
            Assert.That(actual.AttackRange, Is.EqualTo(expected.AttackRange));
            Assert.That(actual.AttackDamage, Is.EqualTo(expected.AttackDamage));
            Assert.That(actual.AttackCooldownSeconds, Is.EqualTo(expected.AttackCooldownSeconds));
            Assert.That(actual.KillHeight, Is.EqualTo(expected.KillHeight));
            Assert.That(actual.FallDamage, Is.EqualTo(expected.FallDamage));
            Assert.That(actual.FloorHalfExtents, Is.EqualTo(expected.FloorHalfExtents));
            Assert.That(actual.TargetMaxHealth, Is.EqualTo(expected.TargetMaxHealth));
            Assert.That(actual.TargetHalfExtents, Is.EqualTo(expected.TargetHalfExtents));
            Assert.That(actual.TargetPositions.ToArray(), Is.EqualTo(expected.TargetPositions.ToArray()));
            Assert.That(actual.TimeLimitSeconds, Is.EqualTo(expected.TimeLimitSeconds));
            Assert.That(actual.TargetsToWin, Is.EqualTo(expected.TargetsToWin));
            Assert.That(actual.TrophyItemId, Is.EqualTo(expected.TrophyItemId));
            Assert.That(actual.TrophyNameKey, Is.EqualTo(expected.TrophyNameKey));
            Assert.That(actual.TrophyMaxStack, Is.EqualTo(expected.TrophyMaxStack));
            Assert.That(actual.CameraOffset, Is.EqualTo(expected.CameraOffset));
        }
    }
}

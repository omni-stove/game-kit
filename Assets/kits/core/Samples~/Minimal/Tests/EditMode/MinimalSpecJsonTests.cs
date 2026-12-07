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

            AssertSame(spec, MinimalSpec.Default, compareTargetFactions: false);
            Assert.That(
                spec.TargetFactionIds,
                Is.EqualTo(new[] { MinimalFactions.EnemyId, MinimalFactions.AllyId, MinimalFactions.EnemyId, MinimalFactions.EnemyId, MinimalFactions.EnemyId }),
                "the sample shows one friendly target; the code default makes every target an enemy");
            Assert.That(MinimalSpec.Default.TargetFactionIds.Distinct(), Is.EqualTo(new[] { MinimalFactions.EnemyId }));
            Assert.That(
                spec.TargetCodexIds,
                Is.EqualTo(new[] { "minimal.target.left", "minimal.target.ally", "minimal.target.right", "minimal.target.farLeft", "minimal.target.farRight" }),
                "the sample gives every target its own codex entry");
            Assert.That(MinimalSpec.Default.TargetCodexIds, Is.EqualTo(MinimalSpec.Default.TargetFactionIds), "the code default files each target under its faction");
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
                cameraOffset: new Vector3(0f, 4f, -5f),
                attackMaxCharges: 2,
                attackChargeSeconds: 0.75f,
                playerFactionId: "minimal.blue",
                targetFactionIds: new[] { "minimal.red", "minimal.green" },
                playerModifiers: new[]
                {
                    new StatModifier(MinimalStats.MoveSpeedId, "boots", StatModifierKind.PercentAdd, 0.25f),
                    new StatModifier(MinimalStats.JumpSpeedId, "spring", StatModifierKind.Flat, 1.5f, 3f),
                },
                hitStopStrengthId: "tap",
                breakHitStopStrengthId: "smash",
                restartSceneId: "minimal.again",
                targetCodexIds: new[] { "minimal.target.a", "minimal.target.b" },
                hitCameraPunch: 2.25f,
                hitScreenPulseId: "minimal.flash",
                noticeSeconds: 2.75f);

            AssertSame(MinimalSpecJson.Parse(MinimalSpecJson.Write(spec), "written"), spec);
        }

        [Test]
        public void TheCodexIdsFollowTheTargetsAndDefaultToTheFactions()
        {
            var written = MinimalSpecJson.Parse(
                "{ \"targetPositions\": [[1, 0, 2], [3, 0, 4]], \"targetsToWin\": 1,"
                + " \"targetFactionIds\": [\"minimal.enemy\", \"minimal.ally\"], \"targetCodexIds\": [\"minimal.target.a\", \"minimal.target.b\"] }",
                "codex");
            var omitted = MinimalSpecJson.Parse(
                "{ \"targetPositions\": [[1, 0, 2], [3, 0, 4]], \"targetsToWin\": 1, \"targetFactionIds\": [\"minimal.enemy\", \"minimal.ally\"] }",
                "no codex");

            Assert.That(written.TargetCodexIds, Is.EqualTo(new[] { "minimal.target.a", "minimal.target.b" }));
            Assert.That(omitted.TargetCodexIds, Is.EqualTo(new[] { MinimalFactions.EnemyId, MinimalFactions.AllyId }));
            Assert.That(new MinimalGame(written).Targets.Select(t => t.CodexId), Is.EqualTo(new[] { "minimal.target.a", "minimal.target.b" }));
        }

        [Test]
        public void ReadsTheNewItems()
        {
            var spec = MinimalSpecJson.Parse(
                "{ \"targetPositions\": [[1, 0, 2], [3, 0, 4]], \"targetsToWin\": 1,"
                + " \"attackMaxCharges\": 4, \"attackChargeSeconds\": 0.5, \"attackCooldownSeconds\": 0.1,"
                + " \"playerFactionId\": \"minimal.player\", \"targetFactionIds\": [\"minimal.ally\", \"minimal.enemy\"],"
                + " \"playerModifiers\": ["
                + "   { \"statId\": \"minimal.moveSpeed\", \"sourceId\": \"boots\", \"kind\": \"PercentAdd\", \"value\": 0.2 },"
                + "   { \"statId\": \"minimal.jumpSpeed\", \"sourceId\": \"spring\", \"kind\": \"Multiply\", \"value\": 1.5, \"durationSeconds\": 2 }"
                + " ],"
                + " \"hitStopStrengthId\": \"medium\", \"breakHitStopStrengthId\": \"light\", \"restartSceneId\": \"minimal.again\","
                + " \"hitCameraPunch\": 3, \"hitScreenPulseId\": \"explosion\", \"noticeSeconds\": 4 }",
                "new items");

            Assert.That(spec.AttackMaxCharges, Is.EqualTo(4));
            Assert.That(spec.AttackChargeSeconds, Is.EqualTo(0.5f));
            Assert.That(spec.AttackCooldown.CooldownSeconds, Is.EqualTo(0.1f));
            Assert.That(spec.AttackCooldown.Id, Is.EqualTo(MinimalSpec.AttackCooldownId));
            Assert.That(spec.PlayerFactionId, Is.EqualTo(MinimalFactions.PlayerId));
            Assert.That(spec.TargetFactionIds, Is.EqualTo(new[] { MinimalFactions.AllyId, MinimalFactions.EnemyId }));
            Assert.That(spec.PlayerModifiers, Has.Count.EqualTo(2));
            Assert.That(spec.PlayerModifiers[0].StatId, Is.EqualTo(MinimalStats.MoveSpeedId));
            Assert.That(spec.PlayerModifiers[0].SourceId, Is.EqualTo("boots"));
            Assert.That(spec.PlayerModifiers[0].Kind, Is.EqualTo(StatModifierKind.PercentAdd));
            Assert.That(spec.PlayerModifiers[0].Value, Is.EqualTo(0.2f));
            Assert.That(spec.PlayerModifiers[0].Expires, Is.False, "no durationSeconds means it does not wear off");
            Assert.That(spec.PlayerModifiers[1].Kind, Is.EqualTo(StatModifierKind.Multiply));
            Assert.That(spec.PlayerModifiers[1].DurationSeconds, Is.EqualTo(2f));
            Assert.That(spec.HitStopStrengthId, Is.EqualTo(HitStopSpec.MediumId));
            Assert.That(spec.BreakHitStopStrengthId, Is.EqualTo(HitStopSpec.LightId));
            Assert.That(spec.RestartSceneId, Is.EqualTo("minimal.again"));
            Assert.That(spec.HitCameraPunch, Is.EqualTo(3f));
            Assert.That(spec.HitScreenPulseId, Is.EqualTo(ScreenEffectSpec.ExplosionId));
            Assert.That(spec.NoticeSeconds, Is.EqualTo(4f));
            Assert.That(MinimalHud.NoticeSeconds(spec), Is.EqualTo(4f), "the HUD keeps a notice for the configured time");
            Assert.That(spec.Stats.Find(MinimalStats.MoveSpeedId).BaseValue, Is.EqualTo(MinimalSpec.DefaultMoveSpeed));
            Assert.That(spec.Stats.Find(MinimalStats.JumpSpeedId).BaseValue, Is.EqualTo(MinimalSpec.DefaultJumpSpeed));
        }

        [Test]
        public void LeavingTheNewItemsOutReadsTheirDefaults()
        {
            var spec = MinimalSpecJson.Parse("{ \"targetPositions\": [[1, 0, 2], [3, 0, 4]], \"targetsToWin\": 2 }", "short");

            Assert.That(spec.AttackMaxCharges, Is.EqualTo(MinimalSpec.DefaultAttackMaxCharges));
            Assert.That(spec.AttackChargeSeconds, Is.EqualTo(MinimalSpec.DefaultAttackChargeSeconds));
            Assert.That(spec.PlayerFactionId, Is.EqualTo(MinimalSpec.DefaultPlayerFactionId));
            Assert.That(spec.TargetFactionIds, Is.EqualTo(new[] { MinimalSpec.DefaultTargetFactionId, MinimalSpec.DefaultTargetFactionId }));
            Assert.That(spec.PlayerModifiers, Is.Empty);
            Assert.That(spec.HitStopStrengthId, Is.EqualTo(MinimalSpec.DefaultHitStopStrengthId));
            Assert.That(spec.BreakHitStopStrengthId, Is.EqualTo(MinimalSpec.DefaultBreakHitStopStrengthId));
            Assert.That(spec.RestartSceneId, Is.EqualTo(MinimalSpec.DefaultRestartSceneId));
            Assert.That(spec.HitCameraPunch, Is.EqualTo(MinimalSpec.DefaultHitCameraPunch));
            Assert.That(spec.HitScreenPulseId, Is.EqualTo(ScreenEffectSpec.HitId));
            Assert.That(spec.NoticeSeconds, Is.EqualTo(MinimalSpec.DefaultNoticeSeconds));
            Assert.That(MinimalHud.NoticeSeconds(null), Is.EqualTo(MinimalSpec.DefaultNoticeSeconds), "a notice before the tuning is read uses the default");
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
        [TestCase("{ \"attackMaxCharges\": 0 }", "attackMaxCharges")]
        [TestCase("{ \"attackChargeSeconds\": 0 }", "attackChargeSeconds")]
        [TestCase("{ \"playerFactionId\": \" \" }", "playerFactionId")]
        [TestCase("{ \"targetFactionIds\": [\"minimal.enemy\"] }", "targetFactionIds")]
        [TestCase("{ \"targetFactionIds\": [\"minimal.enemy\", 2, \"minimal.enemy\", \"minimal.enemy\", \"minimal.enemy\"] }", "targetFactionIds[1]")]
        [TestCase("{ \"playerModifiers\": [{ \"statId\": \"minimal.health\", \"sourceId\": \"a\", \"kind\": \"Flat\", \"value\": 1 }] }", "playerModifiers")]
        [TestCase("{ \"playerModifiers\": [{ \"statId\": \"minimal.moveSpeed\", \"sourceId\": \"a\", \"kind\": \"Sideways\", \"value\": 1 }] }", "playerModifiers[0].kind")]
        [TestCase("{ \"playerModifiers\": [{ \"statId\": \"minimal.moveSpeed\", \"sourceId\": \"a\", \"kind\": \"Flat\" }] }", "playerModifiers[0].value")]
        [TestCase("{ \"playerModifiers\": [{ \"statId\": \"minimal.moveSpeed\", \"sourceId\": \"a\", \"kind\": \"Flat\", \"value\": 1, \"durationSeconds\": 0 }] }", "playerModifiers[0].durationSeconds")]
        [TestCase("{ \"playerModifiers\": [{ \"statId\": \"minimal.moveSpeed\", \"kind\": \"Flat\", \"value\": 1 }] }", "playerModifiers[0].sourceId")]
        [TestCase(
            "{ \"playerModifiers\": [{ \"statId\": \"minimal.moveSpeed\", \"sourceId\": \"a\", \"kind\": \"Flat\", \"value\": 1 },"
            + " { \"statId\": \"minimal.moveSpeed\", \"sourceId\": \"a\", \"kind\": \"Flat\", \"value\": 2 }] }",
            "playerModifiers")]
        [TestCase("{ \"hitStopStrengthId\": \"\" }", "hitStopStrengthId")]
        [TestCase("{ \"breakHitStopStrengthId\": \"\" }", "breakHitStopStrengthId")]
        [TestCase("{ \"restartSceneId\": \"\" }", "restartSceneId")]
        [TestCase("{ \"hitCameraPunch\": -1 }", "hitCameraPunch")]
        [TestCase("{ \"hitScreenPulseId\": \"\" }", "hitScreenPulseId")]
        [TestCase("{ \"noticeSeconds\": 0 }", "noticeSeconds")]
        [TestCase("{ \"targetCodexIds\": [\"minimal.target.a\"] }", "targetCodexIds")]
        [TestCase("{ \"targetCodexIds\": [\"a\", \"b\", \" \", \"d\", \"e\"] }", "targetCodexIds")]
        [TestCase("{ \"targetCodexIds\": [\"a\", 2, \"c\", \"d\", \"e\"] }", "targetCodexIds[1]")]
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

        private static void AssertSame(MinimalSpec actual, MinimalSpec expected, bool compareTargetFactions = true)
        {
            Assert.That(actual.AttackMaxCharges, Is.EqualTo(expected.AttackMaxCharges));
            Assert.That(actual.AttackChargeSeconds, Is.EqualTo(expected.AttackChargeSeconds));
            Assert.That(actual.PlayerFactionId, Is.EqualTo(expected.PlayerFactionId));
            if (compareTargetFactions)
            {
                Assert.That(actual.TargetFactionIds.ToArray(), Is.EqualTo(expected.TargetFactionIds.ToArray()));
                Assert.That(actual.TargetCodexIds.ToArray(), Is.EqualTo(expected.TargetCodexIds.ToArray()));
            }

            Assert.That(actual.PlayerModifiers, Has.Count.EqualTo(expected.PlayerModifiers.Count));
            for (var i = 0; i < expected.PlayerModifiers.Count; i++)
            {
                Assert.That(actual.PlayerModifiers[i].StatId, Is.EqualTo(expected.PlayerModifiers[i].StatId));
                Assert.That(actual.PlayerModifiers[i].SourceId, Is.EqualTo(expected.PlayerModifiers[i].SourceId));
                Assert.That(actual.PlayerModifiers[i].Kind, Is.EqualTo(expected.PlayerModifiers[i].Kind));
                Assert.That(actual.PlayerModifiers[i].Value, Is.EqualTo(expected.PlayerModifiers[i].Value));
                Assert.That(actual.PlayerModifiers[i].DurationSeconds, Is.EqualTo(expected.PlayerModifiers[i].DurationSeconds));
            }

            Assert.That(actual.HitStopStrengthId, Is.EqualTo(expected.HitStopStrengthId));
            Assert.That(actual.BreakHitStopStrengthId, Is.EqualTo(expected.BreakHitStopStrengthId));
            Assert.That(actual.RestartSceneId, Is.EqualTo(expected.RestartSceneId));
            Assert.That(actual.HitCameraPunch, Is.EqualTo(expected.HitCameraPunch));
            Assert.That(actual.HitScreenPulseId, Is.EqualTo(expected.HitScreenPulseId));
            Assert.That(actual.NoticeSeconds, Is.EqualTo(expected.NoticeSeconds));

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

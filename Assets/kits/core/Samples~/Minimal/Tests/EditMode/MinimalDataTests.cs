using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameKit.Samples.Minimal.Tests
{
    public sealed class MinimalDataTests
    {
        [Test]
        public void TheSampleFactionsMakeTheEnemyHostileAndTheAllyFriendly()
        {
            var factions = MinimalData.ReadFactions(Text(MinimalResources.FactionsPath), MinimalResources.FactionsPath);

            Assert.That(factions.Factions.Select(f => f.Id), Is.EqualTo(new[] { MinimalFactions.PlayerId, MinimalFactions.EnemyId, MinimalFactions.AllyId }));
            Assert.That(factions.IsHostile(MinimalFactions.PlayerId, MinimalFactions.EnemyId), Is.True);
            Assert.That(factions.IsFriendly(MinimalFactions.PlayerId, MinimalFactions.AllyId), Is.True);
            Assert.That(factions.IsNeutral(MinimalFactions.EnemyId, MinimalFactions.AllyId), Is.True);
            foreach (var faction in MinimalFactions.Default.Factions)
            {
                foreach (var other in MinimalFactions.Default.Factions)
                {
                    Assert.That(
                        factions.Relation(faction.Id, other.Id),
                        Is.EqualTo(MinimalFactions.Default.Relation(faction.Id, other.Id)),
                        faction.Id + " to " + other.Id + ": the JSON writes out the code default");
                }
            }
        }

        [Test]
        public void TheSampleTuningFitsTheSampleFactionsWithOneFriendlyTarget()
        {
            var spec = MinimalBootstrap.ReadSpec(Text(MinimalResources.TuningPath), MinimalResources.TuningPath);
            var factions = MinimalData.ReadFactions(Text(MinimalResources.FactionsPath), MinimalResources.FactionsPath);

            Assert.That(MinimalBootstrap.TryCheck(spec, factions, out var friendly, out var problem), Is.True, problem);
            Assert.That(friendly, Is.EqualTo(new[] { false, true, false, false, false }));

            var game = new MinimalGame(spec, factions);
            Assert.That(game.Targets.Count(t => t.IsHostile), Is.GreaterThanOrEqualTo(spec.TargetsToWin), "the sample can still be won");
        }

        [Test]
        public void TryCheckReportsTuningThatCannotBeWon()
        {
            var spec = new MinimalSpec(
                targetPositions: new[] { new System.Numerics.Vector3(0f, 0f, 3f) },
                targetFactionIds: new[] { MinimalFactions.AllyId },
                targetsToWin: 1);

            Assert.That(MinimalBootstrap.TryCheck(spec, MinimalFactions.Default, out var friendly, out var problem), Is.False);
            Assert.That(friendly, Is.Null);
            Assert.That(problem, Does.Contain("targetsToWin"));
        }

        [Test]
        public void TheSampleHitStopHasTheStrengthsTheTuningNames()
        {
            var hitStop = MinimalData.ReadHitStop(Text(MinimalResources.HitStopPath), MinimalResources.HitStopPath);
            var spec = MinimalBootstrap.ReadSpec(Text(MinimalResources.TuningPath), MinimalResources.TuningPath);

            Assert.That(hitStop.Reason, Is.EqualTo(HitStopSpec.DefaultReason));
            Assert.That(hitStop.Find(spec.HitStopStrengthId), Is.Not.Null, spec.HitStopStrengthId);
            Assert.That(hitStop.Find(spec.BreakHitStopStrengthId), Is.Not.Null, spec.BreakHitStopStrengthId);
            Assert.That(
                hitStop.Find(spec.BreakHitStopStrengthId).Seconds,
                Is.GreaterThan(hitStop.Find(spec.HitStopStrengthId).Seconds),
                "breaking a target stops longer than hitting it, so HitStop keeps the break");
        }

        [Test]
        public void AHitStopsTimeAndTheStopRunsOutInRealTime()
        {
            var arbitration = new TimeScaleArbitration();
            var hitStop = new HitStop(MinimalData.ReadHitStop(Text(MinimalResources.HitStopPath), MinimalResources.HitStopPath), arbitration);

            var light = hitStop.Hit(HitStopSpec.LightId, MinimalBootstrap.HitStopRule, false);
            var heavy = hitStop.Hit(HitStopSpec.HeavyId, MinimalBootstrap.HitStopRule, false);

            Assert.That(light.Outcome, Is.EqualTo(HitStopOutcome.Requested));
            Assert.That(heavy.Outcome, Is.EqualTo(HitStopOutcome.Requested));
            Assert.That(arbitration.Step(0f, false, 1f, 0.02f, null, out var scale, out _), Is.True);
            Assert.That(scale, Is.EqualTo(0.02f));

            Assert.That(arbitration.Step(0.2f, false, scale, 0.02f * scale, null, out var restored, out var fixedDelta), Is.True);
            Assert.That(restored, Is.EqualTo(1f));
            Assert.That(fixedDelta, Is.EqualTo(0.02f));
        }

        [Test]
        public void TheSampleSceneTransitionKnowsTheRestartScene()
        {
            var transition = MinimalData.ReadSceneTransition(Text(MinimalResources.SceneTransitionPath), MinimalResources.SceneTransitionPath);
            var spec = MinimalBootstrap.ReadSpec(Text(MinimalResources.TuningPath), MinimalResources.TuningPath);

            var scene = transition.Find(spec.RestartSceneId);
            Assert.That(scene, Is.Not.Null, spec.RestartSceneId);
            Assert.That(scene.ScenePath, Is.EqualTo("Minimal"), "the scene builder saves Minimal.unity");
            Assert.That(transition.FadeOutSeconds, Is.GreaterThan(0f), "Enter fades out before playing again");
            Assert.That(transition.FadeInSeconds, Is.GreaterThan(0f));
            Assert.That(transition.MinimumLoadingSeconds, Is.EqualTo(2f), "long enough to read the loading hint");
        }

        [TestCase("Minimal", "Minimal", "Assets/Samples/GameKitMinimal/Scenes/Minimal.unity", true)]
        [TestCase("minimal", "Minimal", "Assets/Samples/GameKitMinimal/Scenes/Minimal.unity", true)]
        [TestCase("Assets/Samples/GameKitMinimal/Scenes/Minimal.unity", "Minimal", "Assets/Samples/GameKitMinimal/Scenes/Minimal.unity", true)]
        [TestCase("Assets/Samples/GameKitMinimal/Scenes/Minimal", "Minimal", "Assets/Samples/GameKitMinimal/Scenes/Minimal.unity", true)]
        [TestCase(@"Assets\Samples\GameKitMinimal\Scenes\Minimal.unity", "Minimal", "Assets/Samples/GameKitMinimal/Scenes/Minimal.unity", true)]
        [TestCase("Other", "Minimal", "Assets/Samples/GameKitMinimal/Scenes/Minimal.unity", false)]
        [TestCase(" ", "Minimal", "Assets/Samples/GameKitMinimal/Scenes/Minimal.unity", false)]
        [TestCase("Minimal", "", "", false)]
        public void TheRestartReloadsInPlaceOnlyWhenTheDataNamesTheActiveScene(string scenePath, string name, string path, bool expected)
        {
            Assert.That(MinimalBootstrap.NamesScene(scenePath, name, path), Is.EqualTo(expected));
        }

        [Test]
        public void EveryButtonGlyphKeyHasTextInEveryLanguage()
        {
            var glyphs = MinimalData.ReadButtonGlyphs(Text(MinimalResources.ButtonGlyphsPath), MinimalResources.ButtonGlyphsPath);
            var keys = glyphs.Actions.Select(a => a.Key).Concat(glyphs.Paths.Select(p => p.Key)).ToArray();

            Assert.That(keys, Is.Not.Empty);
            foreach (var code in new[] { "ja", "en" })
            {
                var table = Table(code);
                foreach (var key in keys)
                {
                    Assert.That(table.Contains(key), Is.True, code + ": " + key);
                }
            }
        }

        [Test]
        public void TheSampleVolumeDefaultsAreFullAndUnmuted()
        {
            var defaults = MinimalData.ReadVolumeDefaults(Text(MinimalResources.VolumePath), MinimalResources.VolumePath);

            Assert.That(defaults, Is.EqualTo(VolumeSettings.Default));
        }

        [Test]
        public void VolumeDefaultsFillWhatTheJsonLeavesOut()
        {
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("volume defaults 'partial'"));

            var defaults = MinimalData.ReadVolumeDefaults("{ \"version\": 1, \"musicVolume\": 40, \"masterMuted\": true, \"extra\": 1 }", "partial");

            Assert.That(defaults.VolumePercent(VolumeChannel.Music), Is.EqualTo(40));
            Assert.That(defaults.IsMuted(VolumeChannel.Master), Is.True);
            Assert.That(defaults.VolumePercent(VolumeChannel.Effects), Is.EqualTo(VolumeSettings.DefaultVolumePercent));
        }

        [Test]
        public void UnreadableDataFallsBackToTheDefaultsAndSaysWhere()
        {
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("broken-factions"));
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(MinimalResources.HitStopPath));

            Assert.That(MinimalData.ReadFactions("{ \"factions\": 3 }", "broken-factions"), Is.SameAs(MinimalFactions.Default));
            Assert.That(MinimalData.ReadHitStop(null, null), Is.SameAs(HitStopSpec.Default));
        }

        private static string Text(string resourcePath)
        {
            var asset = Resources.Load<TextAsset>(resourcePath);
            Assert.That(asset, Is.Not.Null, "Resources/" + resourcePath + ".json");
            return asset.text;
        }

        private static StringTable Table(string code)
        {
            var tables = new List<StringTable>();
            foreach (var asset in Resources.LoadAll<TextAsset>(MinimalResources.LocalizationFolder + "/" + code))
            {
                Assert.That(StringTable.TryParse(asset.text, null, out var table, out var error), Is.True, asset.name + ": " + error);
                tables.Add(table);
            }

            return StringTable.Merge(tables);
        }
    }
}

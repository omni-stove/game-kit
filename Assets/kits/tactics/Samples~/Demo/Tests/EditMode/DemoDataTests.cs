using System.Collections.Generic;
using System.Linq;
using GameKit.Navigation;
using NUnit.Framework;
using Tactics.Core;
using Tactics.Runtime;
using Tactics.Samples.Demo.Editor;
using UnityEditor;
using UnityEngine;

namespace Tactics.Samples.Demo.Tests
{
    // サンプルの JSON が 1 つでも読めないと、ContentJson はそのファイルを黙ってキットの既定値に戻し、キットの盤のまま遊ぶことになる。
    public sealed class DemoDataTests
    {
        [Test]
        public void EveryFileIsInTheSampleResourcesFolder()
        {
            var data = DemoSceneBuilder.LoadData();

            Assert.That(data.Names, Is.EqualTo(ResourcePaths.Files));
            Assert.That(data.Names, Does.Contain(ResourcePaths.SoundsFile).And.Contain(ResourcePaths.FeedbackFile));
            foreach (var name in data.Names)
            {
                var asset = data[name];
                Assert.That(asset, Is.Not.Null, name);
                Assert.That(AssetDatabase.GetAssetPath(asset), Does.Contain("/Resources/" + DemoSceneBuilder.ResourcesFolder + "/"));
                Assert.That(AssetDatabase.GetAssetPath(asset), Does.Not.Contain("kits/tactics/Resources"), "not the kit's own file");
            }
        }

        [Test]
        public void TheFilesReadWithoutProblems()
        {
            var problems = new List<string>();

            var content = Bootstrap.LoadContent(DemoSceneBuilder.LoadData(), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(Content.Default), "the files were read, not replaced by the defaults");
        }

        [Test]
        public void EachFileParsesOnItsOwn()
        {
            var data = DemoSceneBuilder.LoadData();
            var rules = data[ResourcePaths.RulesFile];
            var terrain = data[ResourcePaths.TerrainFile];
            var units = data[ResourcePaths.UnitsFile];
            var ai = data[ResourcePaths.AiFile];
            var map = data[ResourcePaths.MapFile];

            Assert.DoesNotThrow(() => RulesJson.Parse(rules.text, rules.name));
            Assert.DoesNotThrow(() => TerrainJson.Parse(terrain.text, terrain.name));
            Assert.DoesNotThrow(() => UnitJson.Parse(units.text, units.name));
            Assert.DoesNotThrow(() => AiJson.Parse(ai.text, ai.name));
            Assert.DoesNotThrow(() => MapJson.Parse(map.text, map.name));
        }

        [Test]
        public void TheInputActionsLoad()
        {
            var data = DemoSceneBuilder.LoadData();
            var rulesFile = data[ResourcePaths.RulesFile];
            var rules = RulesJson.Parse(rulesFile.text, rulesFile.name);

            using (var controls = Controls.Load(data[ResourcePaths.InputActionsFile].text, rules))
            {
                var endTurn = controls.EndTurn.bindings.Select(b => b.path).ToArray();
                Assert.That(endTurn, Does.Contain("<Keyboard>/e"), "the kit's key still ends the turn");
                Assert.That(endTurn, Does.Contain("<Keyboard>/tab"), "the sample adds its own key");

                var pause = controls.Pause.bindings.Select(b => b.path).ToArray();
                Assert.That(pause, Does.Contain("<Keyboard>/escape"));
                Assert.That(pause, Does.Contain("<Gamepad>/start"));
            }
        }

        [Test]
        public void TheSoundsAndFeedbackAreTheSamples()
        {
            var data = DemoSceneBuilder.LoadData();
            var problems = new List<string>();

            var sounds = Bootstrap.LoadSounds(data, problems);
            var feedback = Bootstrap.LoadFeedback(data, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(sounds.MaxVoices, Is.EqualTo(16), "not the kit's default");
            Assert.That(sounds.Sounds.Select(s => s.Key), Is.EquivalentTo(SoundKeys.All));
            Assert.That(sounds.Find(SoundKeys.Cursor).MinIntervalSeconds, Is.EqualTo(0.06f));
            Assert.That(feedback.Feedbacks.Select(f => f.Key), Is.EquivalentTo(new[] { SoundKeys.Killed, SoundKeys.Won, SoundKeys.Lost }));
            foreach (var entry in feedback.Feedbacks)
            {
                Assert.That(sounds.Find(entry.Sound), Is.Not.Null, entry.Key);
            }

            Assert.That(feedback.Find(SoundKeys.Lost).HitStop, Is.EqualTo(GameKit.Core.HitStopSpec.LightId), "the sample stops time on a loss, the kit does not");
        }

        [Test]
        public void TheRulesAreTheSamples()
        {
            var rules = DemoSceneBuilder.LoadContent().Rules;

            Assert.That(rules.MinDamage, Is.EqualTo(0));
            Assert.That(rules.CounterAttack, Is.True);
            Assert.That(rules.CounterMultiplier, Is.EqualTo(0.5f));
            Assert.That(rules.TurnLimit, Is.EqualTo(15));
            Assert.That(rules.AutoEndTurn, Is.False);
            Assert.That(rules.EnemyStepSeconds, Is.EqualTo(0.6f));
            Assert.That(rules.UnitMoveSpeed, Is.EqualTo(4f));
            Assert.That(rules.CursorRepeatDelaySeconds, Is.EqualTo(0.3f));
            Assert.That(rules.CursorRepeatIntervalSeconds, Is.EqualTo(0.1f));
            Assert.That(rules.CellSize, Is.EqualTo(1.2f));
            Assert.That(rules.CellThickness, Is.EqualTo(0.3f));
            Assert.That(rules.UnitRadius, Is.EqualTo(0.4f));
            Assert.That(rules.UnitHeight, Is.EqualTo(1.1f));
            Assert.That(rules.CameraOffset, Is.EqualTo(new System.Numerics.Vector3(0f, 12f, -9f)));
        }

        [Test]
        public void TheTerrainUnitsAndAiAreTheSamples()
        {
            var content = DemoSceneBuilder.LoadContent();

            Assert.That(
                content.Terrain.Terrain.Select(t => t.Id),
                Is.EqualTo(new[] { "grass", "thicket", "hill", "river", "cliff", "ford", "fort" }));
            Assert.That(content.Terrain.Find("fort").Defense, Is.EqualTo(3));
            Assert.That(content.Terrain.Find("ford").MoveCost, Is.EqualTo(3));
            Assert.That(content.Terrain.Find("river").Passable, Is.False);

            Assert.That(
                content.Units.Kinds.Select(k => k.Id),
                Is.EqualTo(new[] { "knight", "spearman", "crossbow", "mage", "brute" }));
            var crossbow = content.Units.Find("crossbow");
            Assert.That(crossbow.MinRange, Is.EqualTo(2));
            Assert.That(crossbow.MaxRange, Is.EqualTo(3));
            Assert.That(crossbow.AiId, Is.EqualTo("sniper"));
            Assert.That(content.Units.Find("brute").MaxHealth, Is.EqualTo(34));

            Assert.That(content.Ai.Profiles.Select(p => p.Id), Is.EqualTo(new[] { "charge", "sniper", "guard" }));
            Assert.That(content.Ai.Find("guard").ApproachWeight, Is.EqualTo(0f));
        }

        [Test]
        public void TheMapIsTheSamples()
        {
            var map = DemoSceneBuilder.LoadContent().Map;

            Assert.That(map.Width, Is.EqualTo(14));
            Assert.That(map.Height, Is.EqualTo(8));
            Assert.That(map.Units, Has.Count.EqualTo(12));
            Assert.That(map.Units.Count(u => u.Team == Faction.Player), Is.EqualTo(5));
            Assert.That(map.Units.Count(u => u.Team == Faction.Enemy), Is.EqualTo(7));
            Assert.That(map.Units[0].UnitId, Is.EqualTo("knight"));
            Assert.That(map.Units[0].Cell, Is.EqualTo(new Cell(1, 2)));
            Assert.That(map.TerrainIdAt(new Cell(6, 2)), Is.EqualTo("ford"));
            Assert.That(map.TerrainIdAt(new Cell(9, 1)), Is.EqualTo("fort"));
        }

        [Test]
        public void TheSampleIsNotTheKitDefault()
        {
            var content = DemoSceneBuilder.LoadContent();

            Assert.That(content.Map.Rows, Is.Not.EqualTo(MapSpec.Default.Rows));
            Assert.That(content.Map.Units.Count, Is.Not.EqualTo(MapSpec.Default.Units.Count));
            Assert.That(content.Rules.TurnLimit, Is.Not.EqualTo(RulesSpec.DefaultTurnLimit));
            Assert.That(content.Rules.CellSize, Is.Not.EqualTo(RulesSpec.DefaultCellSize));
            Assert.That(content.Units.Contains(UnitCatalog.SwordsmanId), Is.False);
            Assert.That(content.Terrain.Contains(TerrainCatalog.PlainId), Is.False);
        }
    }
}

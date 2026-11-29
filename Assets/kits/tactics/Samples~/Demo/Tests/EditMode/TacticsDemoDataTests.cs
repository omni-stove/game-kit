using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tactics.Core;
using Tactics.Runtime;
using Tactics.Samples.Demo.Editor;
using UnityEditor;
using UnityEngine;

namespace Tactics.Samples.Demo.Tests
{
    // サンプルの JSON が 1 つでも読めないと、TacticsContentJson はそのファイルを黙ってキットの既定値に戻し、キットの盤のまま遊ぶことになる。
    public sealed class TacticsDemoDataTests
    {
        [Test]
        public void EveryFileIsInTheSampleResourcesFolder()
        {
            var data = TacticsDemoSceneBuilder.LoadData();

            foreach (var asset in new[] { data.Rules, data.Terrain, data.Units, data.Ai, data.Map, data.InputActions })
            {
                Assert.That(asset, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(asset), Does.Contain("/Resources/" + TacticsDemoSceneBuilder.ResourcesFolder + "/"));
                Assert.That(AssetDatabase.GetAssetPath(asset), Does.Not.Contain("kits/tactics/Resources"), "not the kit's own file");
            }
        }

        [Test]
        public void TheFilesReadWithoutProblems()
        {
            var problems = new List<string>();

            var content = TacticsBootstrap.LoadContent(TacticsDemoSceneBuilder.LoadData(), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(TacticsContent.Default), "the files were read, not replaced by the defaults");
        }

        [Test]
        public void EachFileParsesOnItsOwn()
        {
            var data = TacticsDemoSceneBuilder.LoadData();

            Assert.DoesNotThrow(() => TacticsRulesJson.Parse(data.Rules.text, data.Rules.name));
            Assert.DoesNotThrow(() => TacticsTerrainJson.Parse(data.Terrain.text, data.Terrain.name));
            Assert.DoesNotThrow(() => TacticsUnitJson.Parse(data.Units.text, data.Units.name));
            Assert.DoesNotThrow(() => TacticsAiJson.Parse(data.Ai.text, data.Ai.name));
            Assert.DoesNotThrow(() => TacticsMapJson.Parse(data.Map.text, data.Map.name));
        }

        [Test]
        public void TheInputActionsLoad()
        {
            var data = TacticsDemoSceneBuilder.LoadData();
            var rules = TacticsRulesJson.Parse(data.Rules.text, data.Rules.name);

            using (var controls = TacticsControls.Load(data.InputActions.text, rules))
            {
                var endTurn = controls.EndTurn.bindings.Select(b => b.path).ToArray();
                Assert.That(endTurn, Does.Contain("<Keyboard>/e"), "the kit's key still ends the turn");
                Assert.That(endTurn, Does.Contain("<Keyboard>/tab"), "the sample adds its own key");
            }
        }

        [Test]
        public void TheRulesAreTheSamples()
        {
            var rules = TacticsDemoSceneBuilder.LoadContent().Rules;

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
            var content = TacticsDemoSceneBuilder.LoadContent();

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
            var map = TacticsDemoSceneBuilder.LoadContent().Map;

            Assert.That(map.Width, Is.EqualTo(14));
            Assert.That(map.Height, Is.EqualTo(8));
            Assert.That(map.Units, Has.Count.EqualTo(12));
            Assert.That(map.Units.Count(u => u.Team == TacticsTeam.Player), Is.EqualTo(5));
            Assert.That(map.Units.Count(u => u.Team == TacticsTeam.Enemy), Is.EqualTo(7));
            Assert.That(map.Units[0].UnitId, Is.EqualTo("knight"));
            Assert.That(map.Units[0].Cell, Is.EqualTo(new TacticsCell(1, 2)));
            Assert.That(map.TerrainIdAt(new TacticsCell(6, 2)), Is.EqualTo("ford"));
            Assert.That(map.TerrainIdAt(new TacticsCell(9, 1)), Is.EqualTo("fort"));
        }

        [Test]
        public void TheSampleIsNotTheKitDefault()
        {
            var content = TacticsDemoSceneBuilder.LoadContent();

            Assert.That(content.Map.Rows, Is.Not.EqualTo(TacticsMapSpec.Default.Rows));
            Assert.That(content.Map.Units.Count, Is.Not.EqualTo(TacticsMapSpec.Default.Units.Count));
            Assert.That(content.Rules.TurnLimit, Is.Not.EqualTo(TacticsRulesSpec.DefaultTurnLimit));
            Assert.That(content.Rules.CellSize, Is.Not.EqualTo(TacticsRulesSpec.DefaultCellSize));
            Assert.That(content.Units.Contains(TacticsUnitCatalog.SwordsmanId), Is.False);
            Assert.That(content.Terrain.Contains(TacticsTerrainCatalog.PlainId), Is.False);
        }
    }
}

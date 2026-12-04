using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using Shooter.Core;
using Shooter.Runtime;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    public sealed class SquadCommandActionInstallerTests
    {
        private readonly List<Object> _created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            // プロジェクトの Resources/ShooterKit に置かれた入口の欄に左右されないよう、空の入口に替えておく。
            GameContent.Use(Content("Empty"));
        }

        [TearDown]
        public void TearDown()
        {
            GameContent.Use(null);
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
            GameSignals.ResetAll();
        }

        [Test]
        public void TheShippedFileHasTheDefaults()
        {
            Assert.That(SquadCommandActionInstaller.TuningResourcePath, Is.EqualTo("Tuning/squad"));
            var asset = Resources.Load<TextAsset>(SquadCommandActionInstaller.TuningResourcePath);
            Assert.That(asset, Is.Not.Null, "Resources/Tuning/squad.json ships with the kit");

            var spec = SquadOrderJson.Parse(asset.text, "Resources/Tuning/squad.json");
            Resources.UnloadAsset(asset);

            Assert.That(spec.HoldSeconds, Is.EqualTo(SquadOrderSpec.Default.HoldSeconds));
            Assert.That(spec.MaxDistance, Is.EqualTo(SquadOrderSpec.Default.MaxDistance));
            Assert.That(spec.EnemyAimToleranceDegrees, Is.EqualTo(SquadOrderSpec.Default.EnemyAimToleranceDegrees));
            Assert.That(spec.NearbyRadius, Is.EqualTo(SquadOrderSpec.Default.NearbyRadius));
            Assert.That(spec.FollowDistance, Is.EqualTo(SquadOrderSpec.Default.FollowDistance));
            Assert.That(spec.LeashDistance, Is.EqualTo(SquadOrderSpec.Default.LeashDistance));
        }

        [Test]
        public void TheInstallerAppliesTheEntryFieldToTheController()
        {
            var content = Content("Game");
            content.SquadTuning = Text("GameSquad", "{ \"holdSeconds\": 1.5, \"nearbyRadius\": 12 }");
            GameContent.Use(content);
            var player = Player();

            new SquadCommandActionInstaller().Install(player, GameRules.Default);

            var controller = player.GetComponent<SquadCommandController>();
            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.IsConfigured, Is.True);
            Assert.That(controller.Spec.HoldSeconds, Is.EqualTo(1.5f));
            Assert.That(controller.Spec.NearbyRadius, Is.EqualTo(12f));
            Assert.That(controller.Spec.LeashDistance, Is.EqualTo(15f));
            Assert.That(controller.CreateSpec().HoldSeconds, Is.EqualTo(1.5f), "the value is written to the serialized fields");
        }

        [Test]
        public void TheInstallerFallsBackToResourcesWhenTheEntryIsEmpty()
        {
            var player = Player();
            var controller = player.AddComponent<SquadCommandController>();
            controller.ApplySpec(new SquadOrderSpec(holdSeconds: 2f, nearbyRadius: 5f));

            new SquadCommandActionInstaller().Install(player, GameRules.Default);

            Assert.That(controller.Spec.HoldSeconds, Is.EqualTo(0.5f), "Resources/Tuning/squad.json has 0.5");
            Assert.That(controller.Spec.NearbyRadius, Is.EqualTo(30f));
        }

        [Test]
        public void ABrokenEntryFieldLogsTheItemAndInstallsTheDefaults()
        {
            var content = Content("Broken");
            content.SquadTuning = Text("BrokenSquad", "{ \"holdSeconds\": -1 }");
            GameContent.Use(content);
            LogAssert.Expect(
                LogType.Error,
                new Regex(@"(?s)^\[Tuning\] squad JSON 'GameContent 'Broken' \(BrokenSquad\)' item 'holdSeconds' is invalid: .*; using the default values instead$"));
            var player = Player();

            new SquadCommandActionInstaller().Install(player, GameRules.Default);

            var controller = player.GetComponent<SquadCommandController>();
            Assert.That(controller.Spec.HoldSeconds, Is.EqualTo(SquadOrderSpec.DefaultHoldSeconds));
            Assert.That(SquadCommandActionInstaller.Tuning, Is.SameAs(SquadOrderSpec.Default));
        }

        private GameObject Player()
        {
            var player = new GameObject("Player");
            _created.Add(player);
            return player;
        }

        private GameContent Content(string name)
        {
            var content = Track(ScriptableObject.CreateInstance<GameContent>());
            content.name = name;
            return content;
        }

        private TextAsset Text(string name, string json)
        {
            var asset = Track(new TextAsset(json));
            asset.name = name;
            return asset;
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}

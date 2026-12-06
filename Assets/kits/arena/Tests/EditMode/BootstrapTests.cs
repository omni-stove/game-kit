using System;
using System.Collections.Generic;
using Arena.Core;
using Arena.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arena.Tests
{
    // 差し替えの欄はインスペクタで入れるものなので、テストでも SerializedObject から入れる。
    public sealed class BootstrapTests
    {
        private const string OneStage = "{ \"stages\": [ { \"id\": \"stage.small\", \"nameKey\": \"game.stage.small\", \"width\": 20, \"depth\": 20, "
            + "\"spawns\": [[0, -5], [0, 5]] } ] }";

        private const string OneRobot = "{ \"robots\": [ { \"id\": \"robot.only\", \"nameKey\": \"game.robot.only\", \"loadout\": { "
            + "\"frame\": \"frame.sturdy\", \"legs\": \"legs.spring\", \"gun\": \"gun.needle\", \"bomb\": \"bomb.lob\", \"pod\": \"pod.drifter\" } } ] }";

        private readonly List<Object> _made = new List<Object>();
        private Bootstrap _bootstrap;
        private ArenaStage _stage;

        [SetUp]
        public void SetUp()
        {
            // Edit Mode では AddComponent で Awake が走らないので、読み込みも音の用意もここでは起きない。
            _bootstrap = new GameObject("ArenaBootstrapTest").AddComponent<Bootstrap>();
            _made.Add(_bootstrap.gameObject);
        }

        [TearDown]
        public void TearDown()
        {
            if (_stage != null)
            {
                Object.DestroyImmediate(_stage.gameObject);
            }

            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
        }

        [Test]
        public void WithNoReferenceSetTheContentIsTheKitJsonInResources()
        {
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(Content.Default), "the Resources files were found and read");
            Assert.That(content.Spec.Gravity, Is.EqualTo(Spec.DefaultGravity));
            Assert.That(content.Robots.Contains(RobotCatalog.SwiftId), Is.True);
            Assert.That(content.HasStage(StageSpec.PillarsId), Is.True);
        }

        [Test]
        public void ASetTuningIsReadInsteadOfResources()
        {
            Set("_tuning", Text("custom-tuning", "{ \"cameraDistance\": 11, \"cameraHeight\": 5 }"));
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Spec.CameraDistance, Is.EqualTo(11f));
            Assert.That(content.Spec.CameraHeight, Is.EqualTo(5f));
            Assert.That(content.HasStage(StageSpec.PillarsId), Is.True, "the stages still come from Resources");
        }

        [Test]
        public void SetStagesAreReadInsteadOfResources()
        {
            Set("_stages", Text("custom-stages", OneStage));
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Stages, Has.Count.EqualTo(1));
            Assert.That(content.Stages[0].Id, Is.EqualTo("stage.small"));
        }

        [TestCase("_tuning")]
        [TestCase("_parts")]
        [TestCase("_robots")]
        [TestCase("_stages")]
        [TestCase("_behaviors")]
        public void ASetReferenceThatCannotBeReadIsReportedWithoutLookingInResources(string field)
        {
            Set(field, Text("broken" + field, "{ not json"));
            var problems = new List<string>();

            _bootstrap.ReadContent(problems);

            Assert.That(problems, Has.Count.EqualTo(1), "only the set file is rejected");
            Assert.That(problems[0], Does.StartWith(Log.Tag));
            Assert.That(problems[0], Does.Not.Contain("Resources/"));
        }

        [Test]
        public void ANewBootstrapHasNoFilesSetAndPicksTheKitMatch()
        {
            var files = _bootstrap.Files;

            Assert.That(new Object[] { files.Tuning, files.Parts, files.Robots, files.Stages, files.Behaviors, files.InputActions }, Has.All.Null);
            Assert.That(_bootstrap.FirstRobotId, Is.EqualTo(RobotCatalog.BastionId));
            Assert.That(_bootstrap.SecondRobotId, Is.EqualTo(RobotCatalog.SwiftId));
            Assert.That(_bootstrap.StageId, Is.EqualTo(StageSpec.OpenId));
            Assert.That(_bootstrap.Opponent, Is.SameAs(IdleOpponent.Instance), "the opponent does nothing by default");
            Assert.That(_bootstrap.IsReady, Is.False, "nothing is read before Awake");
        }

        [Test]
        public void UsedFilesFillTheSlotsAndAreReadInsteadOfResources()
        {
            var stages = Text("used-stages", OneStage);
            var input = Text("used-input", Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);

            _bootstrap.Use(new Files { Stages = stages, InputActions = input });

            var serialized = new SerializedObject(_bootstrap);
            Assert.That(serialized.FindProperty("_stages._asset").objectReferenceValue, Is.SameAs(stages), "the slot is saved with the scene");
            Assert.That(_bootstrap.Files.Stages, Is.SameAs(stages));
            Assert.That(_bootstrap.Files.Tuning, Is.Null);
            Assert.That(_bootstrap.ResolveInputActions(), Is.SameAs(input));
            var problems = new List<string>();
            var content = _bootstrap.ReadContent(problems);
            Assert.That(problems, Is.Empty);
            Assert.That(content.Stages[0].Id, Is.EqualTo("stage.small"));
        }

        [Test]
        public void UsingNoFilesEmptiesTheSlots()
        {
            Set("_tuning", Text("custom-tuning", "{ \"cameraDistance\": 11 }"));

            _bootstrap.Use(new Files());

            Assert.That(_bootstrap.Files.Tuning, Is.Null);
            Assert.That(_bootstrap.ReadContent(new List<string>()).Spec.CameraDistance, Is.EqualTo(Spec.DefaultCameraDistance));
            Assert.Throws<ArgumentNullException>(() => _bootstrap.Use(null));
        }

        [Test]
        public void FilesFromAResourcesFolderAreFoundByTheKitFileNames()
        {
            var files = Files.FromResources(ResourcePaths.Folder + "/");

            Assert.That(files.Tuning, Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.TuningPath)));
            Assert.That(files.Parts, Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.PartsPath)));
            Assert.That(files.Robots, Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.RobotsPath)));
            Assert.That(files.Stages, Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.StagesPath)));
            Assert.That(files.Behaviors, Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.BehaviorsPath)));
            Assert.That(files.InputActions, Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath)));

            var missing = Files.FromResources("ArenaNoSuchFolder");
            Assert.That(new Object[] { missing.Tuning, missing.Parts, missing.Robots, missing.Stages, missing.Behaviors, missing.InputActions }, Has.All.Null);
            Assert.Throws<ArgumentException>(() => Files.FromResources(" "));
        }

        [Test]
        public void WithNoInputActionsSetTheKitFileIsUsed()
        {
            Assert.That(_bootstrap.ResolveInputActions(), Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath)));
        }

        [Test]
        public void SetInputActionsAreUsedInsteadOfTheKitFile()
        {
            var input = Text("custom-input", Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);
            Set("_inputActions", input);

            Assert.That(_bootstrap.ResolveInputActions(), Is.SameAs(input));
        }

        [Test]
        public void TheChosenRobotsAndStageMakeTheGame()
        {
            _bootstrap.Choose(RobotCatalog.SwiftId, RobotCatalog.BastionId, StageSpec.PillarsId);
            var problems = new List<string>();

            var game = _bootstrap.CreateGame(Content.Default, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(game.RobotSpecOf(Game.FirstId).Id, Is.EqualTo(RobotCatalog.SwiftId));
            Assert.That(game.RobotSpecOf(Game.SecondId).Id, Is.EqualTo(RobotCatalog.BastionId));
            Assert.That(game.Stage.Spec.Id, Is.EqualTo(StageSpec.PillarsId));
        }

        [Test]
        public void AChosenIdMissingFromTheJsonFallsBackInListOrderAndIsReported()
        {
            _bootstrap.Choose("robot.gone", null, "stage.gone");
            var problems = new List<string>();

            var game = _bootstrap.CreateGame(Content.Default, problems);

            Assert.That(game.RobotSpecOf(Game.FirstId).Id, Is.EqualTo(RobotCatalog.Default.Robots[0].Id));
            Assert.That(game.RobotSpecOf(Game.SecondId).Id, Is.EqualTo(RobotCatalog.Default.Robots[1].Id));
            Assert.That(game.Stage.Spec.Id, Is.EqualTo(StageSpec.Defaults[0].Id));
            Assert.That(problems, Is.EqualTo(new[]
            {
                Log.PickMissing(Bootstrap.RobotKind, "robot.gone", RobotCatalog.Default.Robots[0].Id),
                Log.PickMissing(Bootstrap.RobotKind, null, RobotCatalog.Default.Robots[1].Id),
                Log.PickMissing(Bootstrap.StageKind, "stage.gone", StageSpec.Defaults[0].Id),
            }));
        }

        [Test]
        public void WithOneRobotInTheJsonBothSidesUseIt()
        {
            Set("_robots", Text("one-robot", OneRobot));
            var problems = new List<string>();
            var content = _bootstrap.ReadContent(problems);
            Assert.That(problems, Is.Empty);

            var game = _bootstrap.CreateGame(content, problems);

            Assert.That(game.RobotSpecOf(Game.FirstId).Id, Is.EqualTo("robot.only"));
            Assert.That(game.RobotSpecOf(Game.SecondId).Id, Is.EqualTo("robot.only"));
            Assert.That(problems, Has.Count.EqualTo(2), "neither kit robot is in the game's JSON");
            Assert.Throws<ArgumentNullException>(() => Bootstrap.PickRobot(null, "robot.only", 0, problems));
            Assert.Throws<ArgumentNullException>(() => Bootstrap.PickStage(content, StageSpec.OpenId, null));
        }

        [Test]
        public void AnOpponentCanBePluggedInAndClearedBackToIdle()
        {
            var driver = new ScriptedOpponent();

            _bootstrap.Opponent = driver;
            Assert.That(_bootstrap.Opponent, Is.SameAs(driver));

            _bootstrap.Opponent = null;
            Assert.That(_bootstrap.Opponent, Is.SameAs(IdleOpponent.Instance));
            var game = LookTests.Duel(StageSpec.OpenId);
            var frame = IdleOpponent.Instance.Drive(game, Game.SecondId, 0.02f);
            Assert.That(frame.Move, Is.EqualTo(System.Numerics.Vector2.Zero));
            Assert.That(frame.Jump || frame.Dash || frame.FireGun || frame.FireBomb || frame.FirePod, Is.False);
        }

        [Test]
        public void ANewBootstrapHasNoLookOrSoundsToSwapIn()
        {
            var look = _bootstrap.Look;
            Assert.That(look.Floor.IsSet || look.Wall.IsSet || look.Obstacle.IsSet || look.Robot.IsSet || look.Shot.IsSet
                || look.HealthBar.IsSet || look.Material.IsSet, Is.False);
            Assert.That(look.Robots, Is.Empty);

            var sounds = _bootstrap.Sounds;
            Assert.That(sounds.Fire.IsSet || sounds.Hit.IsSet || sounds.Hurt.IsSet || sounds.KnockedDown.IsSet || sounds.Blocked.IsSet
                || sounds.Won.IsSet || sounds.Lost.IsSet || sounds.Draw.IsSet, Is.False);

            _stage = ArenaStage.Create(LookTests.Duel(StageSpec.OpenId), _bootstrap.Look);
            Assert.That(_stage.Robots[0].Find(ArenaStage.BodyName).GetComponent<GameKit.Runtime.StandInTint>(), Is.Not.Null, "the robot is the stand-in capsule");
        }

        [Test]
        public void ARobotPrefabSetOnTheBootstrapIsBuiltIntoTheStage()
        {
            var prefab = new GameObject("CustomRobot");
            _made.Add(prefab);
            Set("_look._robot", prefab);

            _stage = ArenaStage.Create(LookTests.Duel(StageSpec.OpenId), _bootstrap.Look);

            Assert.That(_bootstrap.Look.Robot.Asset, Is.SameAs(prefab));
            Assert.That(_stage.Robots[0].Find(ArenaStage.BodyName).GetComponent<GameKit.Runtime.StandInTint>(), Is.Null, "the robot is a copy of the prefab");
            Assert.That(_stage.Walls[0].Find(ArenaStage.BodyName).GetComponent<GameKit.Runtime.StandInTint>(), Is.Not.Null, "the walls stay stand-ins");
        }

        [Test]
        public void AClipSetOnTheBootstrapIsKeptForItsCueOnly()
        {
            var clip = AudioClip.Create("CustomFire", 1, 1, 44100, false);
            _made.Add(clip);
            Set("_sounds._fire", clip);

            Assert.That(_bootstrap.Sounds.Fire.Asset, Is.SameAs(clip));
            Assert.That(_bootstrap.Sounds.Hit.IsSet, Is.False);
            Assert.That(_bootstrap.Sounds.Won.IsSet, Is.False);
        }

        private TextAsset Text(string name, string text)
        {
            var asset = new TextAsset(text) { name = name };
            _made.Add(asset);
            return asset;
        }

        private void Set(string field, Object asset)
        {
            var serialized = new SerializedObject(_bootstrap);
            var property = serialized.FindProperty(field + "._asset");
            Assert.That(property, Is.Not.Null, field);
            property.objectReferenceValue = asset;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private sealed class ScriptedOpponent : IOpponentDriver
        {
            public InputFrame Drive(Game game, int robotId, float deltaSeconds) => new InputFrame(System.Numerics.Vector2.UnitY, false, false, true, false, false);
        }
    }
}

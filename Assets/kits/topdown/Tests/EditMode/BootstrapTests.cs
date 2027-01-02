using System.Collections.Generic;
using System.Linq;
using GameKit.Runtime;
using NUnit.Framework;
using TopDown.Core;
using TopDown.Runtime;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TopDown.Tests
{
    // 差し替えの欄はインスペクタで入れるものなので、テストでも SerializedObject から入れる。
    public sealed class BootstrapTests
    {
        private const string CustomStamina = "{ \"max\": 70, \"sprintCostPerSecond\": 20, \"regenPerSecond\": 25, \"regenDelaySeconds\": 1, "
            + "\"recoverAmount\": 30, \"dodgeCost\": 25, \"attackCost\": 8 }";

        private const string CustomRooms = "{ \"playerSpawn\": [0, -3], \"rooms\": [ { \"id\": \"only\", \"width\": 10, \"length\": 10, "
            + "\"enemies\": [ { \"kind\": \"grunt\", \"position\": [0, 3] } ] } ] }";

        private static readonly string[] _notTheKitFiles = { ResourcePaths.TuningFile, ResourcePaths.RoomsFile };

        private readonly List<Object> _made = new List<Object>();
        private Bootstrap _bootstrap;
        private ArenaStage _stage;

        [SetUp]
        public void SetUp()
        {
            // Edit Mode では AddComponent で Awake が走らないので、読み込みも音の用意もここでは起きない。
            _bootstrap = new GameObject("TopDownBootstrapTest").AddComponent<Bootstrap>();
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
            var fromResources = Bootstrap.LoadContentFromResources(new List<string>());
            Assert.That(content.Spec.MoveSpeed, Is.EqualTo(fromResources.Spec.MoveSpeed));
            Assert.That(content.Stamina.Max, Is.EqualTo(fromResources.Stamina.Max));
            Assert.That(content.Layout.Rooms.Count, Is.EqualTo(fromResources.Layout.Rooms.Count));
        }

        [Test]
        public void ASetTuningIsReadInsteadOfResources()
        {
            Set("_tuning", Text("custom-tuning", "{ \"moveSpeed\": 9.5, \"cameraOffset\": [0, 20, -3] }"));
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Spec.MoveSpeed, Is.EqualTo(9.5f));
            Assert.That(content.Spec.CameraOffset, Is.EqualTo(new System.Numerics.Vector3(0f, 20f, -3f)));
            Assert.That(content.Layout.Rooms.Count, Is.EqualTo(3), "the rooms still come from Resources");
        }

        [Test]
        public void ASetStaminaIsReadInsteadOfResources()
        {
            Set("_stamina", Text("custom-stamina", CustomStamina));
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Stamina.Max, Is.EqualTo(70f));
        }

        [Test]
        public void SetRoomsAreReadInsteadOfResources()
        {
            Set("_rooms", Text("custom-rooms", CustomRooms));
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Layout.Rooms.Count, Is.EqualTo(1));
            Assert.That(content.Layout.Rooms[0].Id, Is.EqualTo("only"));
            Assert.That(content.Layout.EnemyCount, Is.EqualTo(1));
        }

        [TestCase("_tuning")]
        [TestCase("_stamina")]
        [TestCase("_rooms")]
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
        public void ANewBootstrapHasNoFilesSet()
        {
            var files = _bootstrap.Files;

            Assert.That(files.Names, Is.EqualTo(ResourcePaths.FileNames));
            Assert.That(ResourcePaths.FileNames.Select(files.Get), Has.All.Null);
        }

        [Test]
        public void UsedFilesFillTheSlotsAndAreReadInsteadOfResources()
        {
            var stamina = Text("used-stamina", CustomStamina);
            var rooms = Text("used-rooms", CustomRooms);
            var input = Text("used-input", Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);

            _bootstrap.Use(ResourcePaths.NewFiles()
                .Set(ResourcePaths.StaminaFile, stamina)
                .Set(ResourcePaths.RoomsFile, rooms)
                .Set(ResourcePaths.InputActionsFile, input));

            var serialized = new SerializedObject(_bootstrap);
            Assert.That(serialized.FindProperty("_rooms._asset").objectReferenceValue, Is.SameAs(rooms), "the slot is saved with the scene");
            Assert.That(_bootstrap.Files[ResourcePaths.StaminaFile], Is.SameAs(stamina));
            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.Null);
            Assert.That(_bootstrap.ResolveInputActions(), Is.SameAs(input));
            var problems = new List<string>();
            var content = _bootstrap.ReadContent(problems);
            Assert.That(problems, Is.Empty);
            Assert.That(content.Stamina.Max, Is.EqualTo(70f));
            Assert.That(content.Layout.Rooms[0].Id, Is.EqualTo("only"));
        }

        [Test]
        public void UsingNoFilesEmptiesTheSlots()
        {
            Set("_tuning", Text("custom-tuning", "{ \"moveSpeed\": 9.5 }"));

            _bootstrap.Use(ResourcePaths.NewFiles());

            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.Null);
            Assert.That(_bootstrap.ReadContent(new List<string>()).Spec.MoveSpeed, Is.EqualTo(Bootstrap.LoadContentFromResources(new List<string>()).Spec.MoveSpeed));
            Assert.Throws<System.ArgumentNullException>(() => _bootstrap.Use(null));
        }

        [Test]
        public void FilesWithoutTheKitFileNamesAreRefusedAndLeaveTheSlotsAsTheyWere()
        {
            var tuning = Text("custom-tuning", "{ \"moveSpeed\": 9.5 }");
            Set("_tuning", tuning);
            var other = new DataFileSet(_notTheKitFiles);

            Assert.Throws<System.ArgumentException>(() => _bootstrap.Use(other));
            Assert.Throws<System.ArgumentException>(() => Bootstrap.LoadContent(other, new List<string>()));
            Assert.Throws<System.ArgumentNullException>(() => Bootstrap.LoadContent((DataFileSet)null, new List<string>()));
            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.SameAs(tuning));
        }

        [Test]
        public void FilesFromAResourcesFolderAreFoundByTheKitFileNames()
        {
            var files = ResourcePaths.FromResources(ResourcePaths.Folder + "/");

            Assert.That(files[ResourcePaths.TuningFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.TuningPath)));
            Assert.That(files[ResourcePaths.StaminaFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.StaminaPath)));
            Assert.That(files[ResourcePaths.EnemiesFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.EnemiesPath)));
            Assert.That(files[ResourcePaths.BehaviorsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.BehaviorsPath)));
            Assert.That(files[ResourcePaths.RoomsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.RoomsPath)));
            Assert.That(files[ResourcePaths.FeedbackFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.FeedbackPath)));
            Assert.That(files[ResourcePaths.SoundsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.SoundsPath)));
            Assert.That(files[ResourcePaths.TouchControlsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath)));
            Assert.That(files[ResourcePaths.InputActionsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath)));
            Assert.That(ResourcePaths.FileNames.Select(files.Get), Has.All.Not.Null, "every kit file is shipped");

            var missing = ResourcePaths.FromResources("TopDownNoSuchFolder");
            Assert.That(ResourcePaths.FileNames.Select(missing.Get), Has.All.Null);
            Assert.Throws<System.ArgumentException>(() => ResourcePaths.FromResources(" "));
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
        public void ANewBootstrapHasNoLookOrSoundsToSwapIn()
        {
            var look = _bootstrap.Look;
            Assert.That(look.Floor.IsSet || look.Wall.IsSet || look.Door.IsSet || look.Player.IsSet || look.Enemy.IsSet
                || look.HealthBar.IsSet || look.Material.IsSet, Is.False);
            Assert.That(look.Enemies, Is.Empty);

            Assert.That(_bootstrap.SoundCatalog, Is.Null);
            Assert.That(_bootstrap.MusicCatalog, Is.Null);
            Assert.That(_bootstrap.Host, Is.Null, "the host is added when the bootstrap wakes up");

            _stage = ArenaStage.Create(new Game(Content.Default), _bootstrap.Look);
            Assert.That(_stage.Player.Find(ArenaStage.BodyName).GetComponent<StandInTint>(), Is.Not.Null, "the player is the stand-in capsule");
        }

        [Test]
        public void APlayerPrefabSetOnTheBootstrapIsBuiltIntoTheStage()
        {
            var prefab = new GameObject("CustomPlayer");
            _made.Add(prefab);
            Set("_look._player", prefab);

            _stage = ArenaStage.Create(new Game(Content.Default), _bootstrap.Look);

            Assert.That(_bootstrap.Look.Player.Asset, Is.SameAs(prefab));
            Assert.That(_stage.Player.Find(ArenaStage.BodyName).GetComponent<StandInTint>(), Is.Null, "the player is a copy of the prefab");
            Assert.That(_stage.Walls[0].Find(ArenaStage.BodyName).GetComponent<StandInTint>(), Is.Not.Null, "the walls stay stand-ins");
        }

        [Test]
        public void TheFirstGameStartsInStartSoListenersAddedInAwakeHearIt()
        {
            var camera = new GameObject("TopDownBootstrapTestCamera").AddComponent<Camera>();
            _made.Add(camera.gameObject);
            _bootstrap.Wire(null, camera);
            var started = new List<Game>();
            _bootstrap.GameStarted += started.Add;

            try
            {
                Call("Awake");

                Assert.That(_bootstrap.Controls, Is.Not.Null);
                Assert.That(_bootstrap.Game, Is.Null, "Awake only reads the files");
                Assert.That(started, Is.Empty);

                Call("Start");
                _stage = _bootstrap.Stage;

                Assert.That(_bootstrap.Game, Is.Not.Null);
                Assert.That(started, Is.EqualTo(new[] { _bootstrap.Game }));
                Assert.That(_bootstrap.Game.State, Is.EqualTo(GameKit.Core.GameModeState.Playing));
                Assert.That(_stage, Is.Not.Null);
                Assert.That(_stage.Fits(_bootstrap.Game, _bootstrap.Look), Is.True);
            }
            finally
            {
                Call("OnDestroy");
                HostCleanup.Release(_bootstrap.Host);
            }
        }

        [Test]
        public void UsedSoundsAndTouchControlsFillTheirSlots()
        {
            var sounds = Text("used-sounds", "{ \"sounds\": [ { \"key\": \"swing\" } ] }");
            var touch = Text("used-touch", "{}");

            _bootstrap.Use(ResourcePaths.NewFiles().Set(ResourcePaths.SoundsFile, sounds).Set(ResourcePaths.TouchControlsFile, touch));

            var serialized = new SerializedObject(_bootstrap);
            Assert.That(serialized.FindProperty("_sounds._asset").objectReferenceValue, Is.SameAs(sounds), "the slot is saved with the scene");
            Assert.That(serialized.FindProperty("_touchControls._asset").objectReferenceValue, Is.SameAs(touch));
            Assert.That(_bootstrap.Files[ResourcePaths.SoundsFile], Is.SameAs(sounds));
            Assert.That(_bootstrap.Files[ResourcePaths.TouchControlsFile], Is.SameAs(touch));
            Assert.That(_bootstrap.ReadSounds(new List<string>()).Sounds.Select(s => s.Key), Is.EqualTo(new[] { SoundKeys.Swing }));
        }

        private TextAsset Text(string name, string text)
        {
            var asset = new TextAsset(text) { name = name };
            _made.Add(asset);
            return asset;
        }

        // Edit Mode では Unity が Awake と Start を呼ばないので、Play と同じ順に手で呼ぶ。
        private void Call(string method)
        {
            typeof(Bootstrap).GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(_bootstrap, null);
        }

        private void Set(string field, Object asset)
        {
            var serialized = new SerializedObject(_bootstrap);
            var property = serialized.FindProperty(field + "._asset");
            Assert.That(property, Is.Not.Null, field);
            property.objectReferenceValue = asset;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

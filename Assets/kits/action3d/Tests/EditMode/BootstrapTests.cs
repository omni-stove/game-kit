using System;
using System.Collections.Generic;
using System.Linq;
using Action3D.Core;
using Action3D.Runtime;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Action3D.Tests
{
    // 差し替えの欄はインスペクタで入れるものなので、テストでも SerializedObject から入れる。
    public sealed class BootstrapTests
    {
        private const string CustomStages = "{ \"hub\": \"only\", \"stages\": [ { \"id\": \"only\", \"start\": [0, 0, 0], "
            + "\"blocks\": [ { \"min\": [-5, -1, -5], \"max\": [5, 0, 5] } ], \"stars\": [ { \"id\": \"only.star\", \"at\": [3, 1, 3] } ] } ] }";

        private static readonly string[] _contentPaths = { ResourcePaths.TuningPath, ResourcePaths.EnemiesPath, ResourcePaths.StagesPath };

        private readonly List<Object> _made = new List<Object>();
        private Bootstrap _bootstrap;
        private float _timeScaleBefore;
        private IPauseState _pauseBefore;
        private GameKit.Core.VolumeSettings _volumeBefore;
        private AppliedControlSettingsOptions _controlOptionsBefore;
        private GameKit.Core.ControlSettings _controlsBefore;

        [SetUp]
        public void SetUp()
        {
            // Awake はポーズの状態と設定を全体へ入れるので、テストの後に戻す。
            _timeScaleBefore = Time.timeScale;
            _pauseBefore = TimeScaleArbiter.Pause;
            _volumeBefore = AppliedVolumeSettings.Current;
            _controlOptionsBefore = AppliedControlSettings.Options;
            _controlsBefore = AppliedControlSettings.Current;

            // Edit Mode では AddComponent で Awake が走らないので、読み込みも音の用意もここでは起きない。
            _bootstrap = new GameObject("Action3DBootstrapTest").AddComponent<Bootstrap>();
            _made.Add(_bootstrap.gameObject);
        }

        [TearDown]
        public void TearDown()
        {
            if (_bootstrap != null)
            {
                if (_bootstrap.Settings != null)
                {
                    _bootstrap.Settings.Close();
                }

                _bootstrap.Controls?.Dispose();
                if (_bootstrap.View != null)
                {
                    Object.DestroyImmediate(_bootstrap.View.gameObject);
                }
            }

            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
            TimeScaleArbiter.CancelAll("test");
            TimeScaleArbiter.Pause = _pauseBefore;
            AppliedVolumeSettings.Apply(_volumeBefore);
            AppliedControlSettings.Configure(_controlOptionsBefore);
            AppliedControlSettings.Apply(_controlsBefore);
            Time.timeScale = _timeScaleBefore;
        }

        [Test]
        public void EveryPathIsADistinctFileInTheKitFolderAndIsThere()
        {
            var paths = _contentPaths.Append(ResourcePaths.CameraPath).Append(ResourcePaths.InputActionsPath).Append(ResourcePaths.FeedbackPath).ToArray();

            Assert.That(paths, Is.Unique);
            foreach (var path in paths)
            {
                Assert.That(path, Does.StartWith(ResourcePaths.Folder + "/"));
                Assert.That(path, Does.Not.EndWith(".json"), "Resources.Load takes the path without its extension");
                Assert.That(Resources.Load<TextAsset>(path), Is.Not.Null, path);
            }
        }

        [Test]
        public void WithNoReferenceSetTheContentIsTheKitJsonInResources()
        {
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);
            var orbit = _bootstrap.ReadOrbit(problems);

            Assert.That(problems, Is.Empty);
            var tuning = Resources.Load<TextAsset>(ResourcePaths.TuningPath);
            Assert.That(content.Spec.RunSpeed, Is.EqualTo(SpecJson.Parse(tuning.text, tuning.name).RunSpeed));
            Assert.That(content.World.Hub.Id, Is.EqualTo(WorldSpec.HubId));
            Assert.That(content.World.Stages.Count, Is.EqualTo(4), "stages.json has the hub, meadow, cavern and tower");
            Assert.That(orbit.Distance, Is.EqualTo(OrbitSpec.DefaultDistance));
        }

        [Test]
        public void AMissingFileIsNamedByItsResourcesPathAndFallsBackToTheDefaults()
        {
            var problems = new List<string>();

            var content = Bootstrap.LoadContent(null, null, null, problems);
            var orbit = Bootstrap.LoadOrbit((TextAsset)null, problems);

            Assert.That(problems, Is.EqualTo(_contentPaths.Append(ResourcePaths.CameraPath).Select(p => "[Action3D] no 'Resources/" + p + ".json' was found; using the built-in defaults")));
            Assert.That(content.Spec.RunSpeed, Is.EqualTo(Spec.DefaultRunSpeed));
            Assert.That(content.World.Stages.Count, Is.EqualTo(WorldSpec.Default.Stages.Count));
            Assert.That(orbit, Is.SameAs(OrbitSpec.Default));
        }

        [Test]
        public void ASetTuningIsReadInsteadOfResources()
        {
            Set("_tuning", Text("custom-tuning", "{ \"runSpeed\": 9.5 }"));
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Spec.RunSpeed, Is.EqualTo(9.5f));
            Assert.That(content.World.Stages.Count, Is.EqualTo(4), "the stages still come from Resources");
        }

        [Test]
        public void SetStagesAreReadInsteadOfResources()
        {
            Set("_stages", Text("custom-stages", CustomStages));
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.World.Stages.Count, Is.EqualTo(1));
            Assert.That(content.World.Hub.Id, Is.EqualTo("only"));
            Assert.That(content.World.TotalStars, Is.EqualTo(1));
        }

        [Test]
        public void ASetCameraIsReadInsteadOfResources()
        {
            Set("_camera", Text("custom-camera", "{ \"distance\": 9, \"invertPitch\": true }"));
            var problems = new List<string>();

            var orbit = _bootstrap.ReadOrbit(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(orbit.Distance, Is.EqualTo(9f));
            Assert.That(orbit.InvertPitch, Is.True);
        }

        [TestCase("_tuning")]
        [TestCase("_enemies")]
        [TestCase("_stages")]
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
        public void ASetCameraThatCannotBeReadFallsBackToTheDefaults()
        {
            Set("_camera", Text("broken-camera", "{ \"minPitch\": 50, \"maxPitch\": 10 }"));
            var problems = new List<string>();

            var orbit = _bootstrap.ReadOrbit(problems);

            Assert.That(orbit, Is.SameAs(OrbitSpec.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith(Log.Tag).And.Contain("broken-camera"));
        }

        [Test]
        public void WithNoReferenceSetTheFeedbackIsTheKitJsonWithEveryKey()
        {
            var problems = new List<string>();

            var feedback = _bootstrap.ReadFeedback(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(feedback.Feedbacks.Select(f => f.Key), Is.EquivalentTo(FeedbackKeys.All));
        }

        [Test]
        public void ASetFeedbackIsReadInsteadOfResources()
        {
            Set("_feedback", Text("custom-feedback", "{ \"feedbacks\": [ { \"key\": \"enemyStomped\", \"hitStop\": \"heavy\" } ] }"));
            var problems = new List<string>();

            var feedback = _bootstrap.ReadFeedback(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(feedback.Feedbacks, Has.Count.EqualTo(1));
            Assert.That(feedback.Find(FeedbackKeys.EnemyStomped).HitStop, Is.EqualTo(GameKit.Core.HitStopSpec.HeavyId));
        }

        [Test]
        public void AFeedbackThatCannotBeReadPlaysNothingAndIsReported()
        {
            Set("_feedback", Text("broken-feedback", "{ \"feedbacks\": [ { \"key\": \"fell\", \"rumble\": { \"low\": 2 } } ] }"));
            var problems = new List<string>();

            var feedback = _bootstrap.ReadFeedback(problems);

            Assert.That(feedback, Is.SameAs(GameKit.Core.FeedbackSpec.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith(Log.Tag).And.Contain("broken-feedback"));
        }

        [Test]
        public void AMissingFeedbackIsNamedByItsResourcesPath()
        {
            var problems = new List<string>();

            var feedback = Bootstrap.LoadFeedback((TextAsset)null, problems);

            Assert.That(feedback, Is.SameAs(GameKit.Core.FeedbackSpec.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Is.EqualTo("[Action3D] no 'Resources/" + ResourcePaths.FeedbackPath + ".json' was found; using the built-in defaults"));
            Assert.Throws<ArgumentNullException>(() => Bootstrap.LoadFeedback((DataFileSet)null, problems));
        }

        [Test]
        public void ANewBootstrapHasNoFilesSet()
        {
            var files = _bootstrap.Files;

            Assert.That(files.Names, Is.EqualTo(ResourcePaths.DataFiles));
            Assert.That(files.Names.Select(name => files[name]), Has.All.Null);
        }

        [Test]
        public void UsedFilesFillTheSlotsAndAreReadInsteadOfResources()
        {
            var stages = Text("used-stages", CustomStages);
            var camera = Text("used-camera", "{ \"distance\": 4 }");
            var input = Text("used-input", Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);

            _bootstrap.Use(ResourcePaths.NewFiles()
                .Set(ResourcePaths.StagesFile, stages)
                .Set(ResourcePaths.CameraFile, camera)
                .Set(ResourcePaths.InputActionsFile, input));

            var serialized = new SerializedObject(_bootstrap);
            Assert.That(serialized.FindProperty("_stages._asset").objectReferenceValue, Is.SameAs(stages), "the slot is saved with the scene");
            Assert.That(_bootstrap.Files[ResourcePaths.CameraFile], Is.SameAs(camera));
            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.Null);
            Assert.That(_bootstrap.ResolveInputActions(), Is.SameAs(input));
            var problems = new List<string>();
            Assert.That(_bootstrap.ReadContent(problems).World.Hub.Id, Is.EqualTo("only"));
            Assert.That(_bootstrap.ReadOrbit(problems).Distance, Is.EqualTo(4f));
            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void UsingNoFilesEmptiesTheSlots()
        {
            Set("_tuning", Text("custom-tuning", "{ \"runSpeed\": 9.5 }"));

            _bootstrap.Use(ResourcePaths.NewFiles());

            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.Null);
            Assert.That(_bootstrap.ReadContent(new List<string>()).Spec.RunSpeed, Is.EqualTo(Spec.DefaultRunSpeed));
            Assert.Throws<ArgumentNullException>(() => _bootstrap.Use(null));
        }

        [Test]
        public void ASetMissingAKitFileNameIsRefusedWithoutChangingTheSlots()
        {
            var tuning = Text("kept-tuning", "{ \"runSpeed\": 9.5 }");
            Set("_tuning", tuning);
            var fewer = new DataFileSet(new[] { ResourcePaths.TuningFile, ResourcePaths.StagesFile }).Set(ResourcePaths.TuningFile, Text("other", "{}"));

            Assert.Throws<ArgumentException>(() => _bootstrap.Use(fewer));
            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.SameAs(tuning));
        }

        [Test]
        public void FilesFromAResourcesFolderAreFoundByTheKitFileNames()
        {
            var files = ResourcePaths.FilesIn(ResourcePaths.Folder + "/");

            Assert.That(files[ResourcePaths.TuningFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.TuningPath)));
            Assert.That(files[ResourcePaths.EnemiesFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.EnemiesPath)));
            Assert.That(files[ResourcePaths.StagesFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.StagesPath)));
            Assert.That(files[ResourcePaths.CameraFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.CameraPath)));
            Assert.That(files[ResourcePaths.InputActionsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath)));
            Assert.That(files[ResourcePaths.FeedbackFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.FeedbackPath)));

            var missing = ResourcePaths.FilesIn("Action3DNoSuchFolder");
            Assert.That(missing.Names.Select(name => missing[name]), Has.All.Null);
            Assert.Throws<ArgumentException>(() => ResourcePaths.FilesIn(" "));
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
            Assert.That(look.Block.IsSet || look.Platform.IsSet || look.Door.IsSet || look.Checkpoint.IsSet || look.Star.IsSet
                || look.Coin.IsSet || look.Player.IsSet || look.Enemy.IsSet || look.Material.IsSet, Is.False);
            Assert.That(look.StageBlocks, Is.Empty);
            Assert.That(look.Enemies, Is.Empty);

            var sounds = _bootstrap.Sounds;
            Assert.That(sounds.Jump.IsSet || sounds.Pound.IsSet || sounds.Coin.IsSet || sounds.Star.IsSet || sounds.DoorOpened.IsSet
                || sounds.Stomp.IsSet || sounds.Hurt.IsSet || sounds.Fell.IsSet || sounds.Won.IsSet || sounds.Lost.IsSet, Is.False);
        }

        [Test]
        public void APlayerPrefabSetOnTheBootstrapIsBuiltIntoTheView()
        {
            var prefab = new GameObject("CustomPlayer");
            _made.Add(prefab);
            Set("_look._player", prefab);

            var view = StageView.Create(new Game(Content.Default), _bootstrap.Look);
            _made.Add(view.gameObject);

            Assert.That(_bootstrap.Look.Player.Asset, Is.SameAs(prefab));
            Assert.That(view.Player.Find(StageView.BodyName).GetComponent<StandInTint>(), Is.Null, "the player is a copy of the prefab");
            Assert.That(view.Blocks[0].Find(StageView.BodyName).GetComponent<StandInTint>(), Is.Not.Null, "the blocks stay stand-ins");
        }

        [Test]
        public void AClipSetOnTheBootstrapIsKeptForItsCueOnly()
        {
            var clip = AudioClip.Create("CustomJump", 1, 1, 44100, false);
            _made.Add(clip);
            Set("_sounds._jump", clip);

            Assert.That(_bootstrap.Sounds.Jump.Asset, Is.SameAs(clip));
            Assert.That(_bootstrap.Sounds.Pound.IsSet, Is.False);
            Assert.That(_bootstrap.Sounds.Won.IsSet, Is.False);
        }

        [Test]
        public void TheSaveSlotFallsBackToTheGameDefaultWhenBlank()
        {
            Assert.That(_bootstrap.SaveSlot, Is.EqualTo(Game.DefaultSaveSlot));

            var serialized = new SerializedObject(_bootstrap);
            serialized.FindProperty("_saveSlot").stringValue = "  ";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(_bootstrap.SaveSlot, Is.EqualTo(Game.DefaultSaveSlot));

            serialized.FindProperty("_saveSlot").stringValue = " my-game ";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(_bootstrap.SaveSlot, Is.EqualTo("my-game"));
        }

        [Test]
        public void AGameSetsItsOwnSaveSlot()
        {
            _bootstrap.UseSaveSlot(" other-game ");

            Assert.That(_bootstrap.SaveSlot, Is.EqualTo("other-game"));
            Assert.That(new SerializedObject(_bootstrap).FindProperty("_saveSlot").stringValue, Is.EqualTo("other-game"), "the slot is saved with the scene");
            Assert.Throws<ArgumentException>(() => _bootstrap.UseSaveSlot(null));
            Assert.Throws<ArgumentException>(() => _bootstrap.UseSaveSlot(" "));
            Assert.That(_bootstrap.SaveSlot, Is.EqualTo("other-game"));
        }

        [Test]
        public void ANewGameNeedsTheJsonReadFirst()
        {
            Assert.Throws<InvalidOperationException>(() => _bootstrap.NewGame());
            Assert.Throws<ArgumentNullException>(() => _bootstrap.UseSaves(null));
            Assert.That(_bootstrap.IsReady, Is.False);
        }

        [Test]
        public void TheFirstGameStartsInStartSoAListenerAddedInAwakeGetsIt()
        {
            var camera = new GameObject("Action3DBootstrapTestCamera").AddComponent<Camera>();
            _made.Add(camera.gameObject);
            _bootstrap.Wire(camera);
            _bootstrap.UseSaves(new EmptyStorage());
            var started = new List<Game>();
            _bootstrap.GameStarted += started.Add;

            Call("Awake");

            Assert.That(_bootstrap.Content, Is.Not.Null);
            Assert.That(_bootstrap.Game, Is.Null);
            Assert.That(started, Is.Empty);

            Call("Start");

            Assert.That(_bootstrap.Game, Is.Not.Null);
            Assert.That(started, Is.EqualTo(new[] { _bootstrap.Game }));
            Assert.That(_bootstrap.IsReady, Is.True);
        }

        [Test]
        public void AGameStartedBeforeStartIsNotStartedAgain()
        {
            var camera = new GameObject("Action3DBootstrapTestCamera").AddComponent<Camera>();
            _made.Add(camera.gameObject);
            _bootstrap.Wire(camera);
            _bootstrap.UseSaves(new EmptyStorage());
            var started = new List<Game>();
            _bootstrap.GameStarted += started.Add;

            Call("Awake");
            _bootstrap.NewGame();
            var game = _bootstrap.Game;
            Call("Start");

            Assert.That(started, Is.EqualTo(new[] { game }));
            Assert.That(_bootstrap.Game, Is.SameAs(game));
        }

        // Edit Mode では Awake と Start が走らないので、Play での順に呼ぶ。
        private void Call(string message)
        {
            typeof(Bootstrap).GetMethod(message, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(_bootstrap, null);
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

        private sealed class EmptyStorage : GameKit.Core.ISaveStorage
        {
            public bool TryRead(string slot, out string text)
            {
                text = null;
                return false;
            }

            public void Write(string slot, string text)
            {
            }

            public void Delete(string slot)
            {
            }
        }
    }
}

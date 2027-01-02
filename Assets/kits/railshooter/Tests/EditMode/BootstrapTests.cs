using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using GameKit.Runtime;
using NUnit.Framework;
using RailShooter.Core;
using RailShooter.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace RailShooter.Tests
{
    // 差し替えの欄はインスペクタで入れるものなので、テストでも SerializedObject から入れる。
    public sealed class BootstrapTests
    {
        private const string CustomPaths = "{ \"paths\": [ { \"id\": \"opening\", \"points\": [[0, 0, 0], [0, 0, 50]], \"speeds\": [25] } ] }";

        private const string CustomStages = "{ \"stages\": [ { \"id\": \"quick\", \"pathId\": \"opening\", "
            + "\"spawns\": [ { \"at\": 1, \"enemyId\": \"turret\", \"ahead\": 30, \"offset\": [0, 0] } ] } ] }";

        private readonly List<Object> _made = new List<Object>();
        private Bootstrap _bootstrap;

        [SetUp]
        public void SetUp()
        {
            // Edit Mode では AddComponent で Awake が走らないので、読み込みも音の用意もここでは起きない。
            _bootstrap = new GameObject("RailShooterBootstrapTest").AddComponent<Bootstrap>();
            _made.Add(_bootstrap.gameObject);
        }

        [TearDown]
        public void TearDown()
        {
            if (_bootstrap != null && _bootstrap.Stage != null)
            {
                Object.DestroyImmediate(_bootstrap.Stage.gameObject);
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
            var view = _bootstrap.ReadView(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Paths, Is.Not.SameAs(PathCatalog.Default), "the kit files were read");
            Assert.That(content.Stages.Contains(StageCatalog.OpeningId), Is.True);
            Assert.That(view, Is.Not.SameAs(ViewSpec.Default), "the kit view file was read");
            Assert.That(view.StepsPerSecond, Is.EqualTo(ViewSpec.DefaultStepsPerSecond));
        }

        [Test]
        public void ASetTuningIsReadInsteadOfResources()
        {
            Set("_tuning", Text("custom-tuning", "{ \"moveSpeed\": 7.5, \"lockOnLimit\": 3 }"));
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Spec.MoveSpeed, Is.EqualTo(7.5f));
            Assert.That(content.Spec.LockOnLimit, Is.EqualTo(3));
            Assert.That(content.Stages.Contains(StageCatalog.OpeningId), Is.True, "the stages still come from Resources");
        }

        [Test]
        public void SetPathsAndStagesAreReadInsteadOfResources()
        {
            Set("_paths", Text("custom-paths", CustomPaths));
            Set("_stages", Text("custom-stages", CustomStages));
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Paths.Find("opening").Points, Has.Count.EqualTo(2));
            Assert.That(content.Stages.Stages, Has.Count.EqualTo(1));
            Assert.That(content.Stages.Stages[0].Id, Is.EqualTo("quick"));
        }

        [Test]
        public void ASetViewIsReadInsteadOfResources()
        {
            Set("_view", Text("custom-view", "{ \"stepsPerSecond\": 30, \"cameraDistance\": 20 }"));
            var problems = new List<string>();

            var view = _bootstrap.ReadView(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(view.StepsPerSecond, Is.EqualTo(30));
            Assert.That(view.CameraDistance, Is.EqualTo(20f));
        }

        [TestCase("_tuning")]
        [TestCase("_paths")]
        [TestCase("_enemies")]
        [TestCase("_stages")]
        [TestCase("_view")]
        public void ASetReferenceThatCannotBeReadIsReportedWithoutLookingInResources(string field)
        {
            Set(field, Text("broken" + field, "{ not json"));
            var problems = new List<string>();

            _bootstrap.ReadContent(problems);
            _bootstrap.ReadView(problems);

            Assert.That(problems, Has.Count.EqualTo(1), "only the set file is rejected");
            Assert.That(problems[0], Does.StartWith(Log.Tag));
            Assert.That(problems[0], Does.Not.Contain("Resources/"));
        }

        [Test]
        public void ANewBootstrapHasNoFilesSet()
        {
            var files = _bootstrap.Files;

            Assert.That(files.Names, Is.EqualTo(ResourcePaths.DataFiles));
            Assert.That(files.Names.Select(name => files[name]), Has.All.Null);
            Assert.That(_bootstrap.StageId, Is.EqualTo(StageCatalog.OpeningId));
        }

        [Test]
        public void UsedFilesFillTheSlotsAndAreReadInsteadOfResources()
        {
            var paths = Text("used-paths", CustomPaths);
            var stages = Text("used-stages", CustomStages);
            var input = Text("used-input", Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);

            _bootstrap.Use(ResourcePaths.NewFiles()
                .Set(ResourcePaths.PathsFile, paths)
                .Set(ResourcePaths.StagesFile, stages)
                .Set(ResourcePaths.InputActionsFile, input));

            var serialized = new SerializedObject(_bootstrap);
            Assert.That(serialized.FindProperty("_stages._asset").objectReferenceValue, Is.SameAs(stages), "the slot is saved with the scene");
            Assert.That(_bootstrap.Files[ResourcePaths.PathsFile], Is.SameAs(paths));
            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.Null);
            Assert.That(_bootstrap.ResolveInputActions(), Is.SameAs(input));
            var content = _bootstrap.ReadContent(new List<string>());
            Assert.That(content.Stages.Stages[0].Id, Is.EqualTo("quick"));
        }

        [Test]
        public void UsingNoFilesEmptiesTheSlots()
        {
            Set("_tuning", Text("custom-tuning", "{ \"moveSpeed\": 7.5 }"));

            _bootstrap.Use(ResourcePaths.NewFiles());

            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.Null);
            Assert.That(_bootstrap.ReadContent(new List<string>()).Spec.MoveSpeed, Is.EqualTo(Bootstrap.LoadContentFromResources(new List<string>()).Spec.MoveSpeed));
            Assert.Throws<System.ArgumentNullException>(() => _bootstrap.Use(null));
        }

        [Test]
        public void ASetMissingAKitFileNameIsRefusedWithoutChangingTheSlots()
        {
            var tuning = Text("kept-tuning", "{ \"moveSpeed\": 7.5 }");
            Set("_tuning", tuning);
            var fewer = new DataFileSet(new[] { ResourcePaths.TuningFile, ResourcePaths.StagesFile }).Set(ResourcePaths.TuningFile, Text("other", "{}"));

            Assert.Throws<System.ArgumentException>(() => _bootstrap.Use(fewer));
            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.SameAs(tuning));
        }

        [Test]
        public void FilesFromAResourcesFolderAreFoundByTheKitFileNames()
        {
            var files = ResourcePaths.FilesIn(ResourcePaths.Folder + "/");

            Assert.That(files[ResourcePaths.TuningFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.TuningPath)));
            Assert.That(files[ResourcePaths.PathsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.PathsPath)));
            Assert.That(files[ResourcePaths.EnemiesFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.EnemiesPath)));
            Assert.That(files[ResourcePaths.StagesFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.StagesPath)));
            Assert.That(files[ResourcePaths.ViewFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.ViewPath)));
            Assert.That(files[ResourcePaths.InputActionsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath)));
            Assert.That(files[ResourcePaths.SoundsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.SoundsPath)));
            Assert.That(files[ResourcePaths.FeedbackFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.FeedbackPath)));
            Assert.That(files[ResourcePaths.TouchControlsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath)));

            var missing = ResourcePaths.FilesIn("RailShooterNoSuchFolder");
            Assert.That(missing.Names.Select(name => missing[name]), Has.All.Null);
            Assert.Throws<System.ArgumentException>(() => ResourcePaths.FilesIn(" "));
        }

        [Test]
        public void SetInputActionsAreUsedInsteadOfTheKitFile()
        {
            Assert.That(_bootstrap.ResolveInputActions(), Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath)));

            var input = Text("custom-input", Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);
            Set("_inputActions", input);

            Assert.That(_bootstrap.ResolveInputActions(), Is.SameAs(input));
        }

        [Test]
        public void AStageThatIsNotInTheJsonFallsBackToTheFirstAndSaysSo()
        {
            var content = Content.Default;
            var problems = new List<string>();

            Assert.That(Bootstrap.PickStage(content, StageCatalog.OpeningId, problems).Id, Is.EqualTo(StageCatalog.OpeningId));
            Assert.That(Bootstrap.PickStage(content, " " + StageCatalog.OpeningId + " ", problems).Id, Is.EqualTo(StageCatalog.OpeningId));
            Assert.That(Bootstrap.PickStage(content, null, problems).Id, Is.EqualTo(content.Stages.Stages[0].Id));
            Assert.That(problems, Is.Empty);

            var picked = Bootstrap.PickStage(content, "nowhere", problems);

            Assert.That(picked.Id, Is.EqualTo(content.Stages.Stages[0].Id));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith(Log.Tag).And.Contain("nowhere"));
        }

        [Test]
        public void NewGameFliesThePickedStageWithTheStageDrawn()
        {
            Set("_paths", Text("custom-paths", CustomPaths));
            Set("_stages", Text("custom-stages", CustomStages));
            var camera = new GameObject("TestCamera").AddComponent<Camera>();
            _made.Add(camera.gameObject);
            _bootstrap.Wire(camera);
            Game started = null;
            _bootstrap.GameStarted += game => started = game;
            var problems = new List<string>();

            Assert.That(_bootstrap.Prepare(problems), Is.True);
            _bootstrap.NewGame();

            Assert.That(problems, Has.Count.EqualTo(1), "the opening stage is not in the set stages, so the first one is flown");
            Assert.That(_bootstrap.StageId, Is.EqualTo("quick"));
            Assert.That(started, Is.SameAs(_bootstrap.Game));
            Assert.That(_bootstrap.Game.Stage.Id, Is.EqualTo("quick"));
            Assert.That(_bootstrap.Stage, Is.Not.Null);
            Assert.That(_bootstrap.Stage.Ship, Is.Not.Null);
            var toShip = _bootstrap.Game.ShipPosition.ToUnity() - camera.transform.position;
            Assert.That(Vector3.Dot(toShip, camera.transform.forward), Is.GreaterThan(0f), "the camera is behind the ship, looking at it");
        }

        [Test]
        public void TicksMoveTheShipAlongThePathAndLogTheEvents()
        {
            Set("_paths", Text("custom-paths", CustomPaths));
            Set("_stages", Text("custom-stages", CustomStages));
            _bootstrap.UseStage("quick");
            Assert.That(_bootstrap.Prepare(new List<string>()), Is.True);
            _bootstrap.NewGame();
            LogAssert.Expect(LogType.Log, new Regex(Regex.Escape(Log.Tag) + " 'turret' appeared at 1"));

            for (var i = 0; i < 6; i++)
            {
                _bootstrap.Tick(InputFrame.None);
            }

            Assert.That(_bootstrap.Game.Runner.Distance, Is.EqualTo(25f * 6f / ViewSpec.DefaultStepsPerSecond).Within(1e-3f));
            Assert.That(_bootstrap.Game.Enemies, Has.Count.EqualTo(1));
        }

        [Test]
        public void ARollPressedAndLetGoOnAFrameWithNoStepRollsOnTheNextStep()
        {
            Set("_paths", Text("custom-paths", CustomPaths));
            Set("_stages", Text("custom-stages", CustomStages));
            _bootstrap.UseStage("quick");
            Assert.That(_bootstrap.Prepare(new List<string>()), Is.True);
            _bootstrap.NewGame();
            var tapped = new InputFrame(System.Numerics.Vector2.Zero, System.Numerics.Vector2.Zero, false, false, false, false, InputFrame.RollPress);

            Assert.That(_bootstrap.Frame(tapped, 0f), Is.EqualTo(0));
            Assert.That(_bootstrap.Game.IsRolling, Is.False);

            Assert.That(_bootstrap.Frame(InputFrame.None, 1f / _bootstrap.View.StepsPerSecond), Is.EqualTo(1));
            Assert.That(_bootstrap.Game.IsRolling, Is.True, "the press is carried to the next step");
        }

        [Test]
        public void ANewGameReplacesTheOldGameAndItsStage()
        {
            Assert.That(_bootstrap.Prepare(new List<string>()), Is.True);
            _bootstrap.NewGame();
            var firstGame = _bootstrap.Game;
            var firstStage = _bootstrap.Stage;

            _bootstrap.NewGame();

            Assert.That(_bootstrap.Game, Is.Not.SameAs(firstGame));
            Assert.That(firstStage == null, Is.True, "the old stage was destroyed");
            Assert.That(_bootstrap.Stage, Is.Not.Null);
        }

        [Test]
        public void AUsedStageIdIsTrimmed()
        {
            Set("_paths", Text("custom-paths", CustomPaths));
            Set("_stages", Text("custom-stages", CustomStages));

            _bootstrap.UseStage("  quick ");

            Assert.That(_bootstrap.StageId, Is.EqualTo("quick"));
            var problems = new List<string>();
            Assert.That(_bootstrap.Prepare(problems), Is.True);
            Assert.That(problems, Is.Empty, "the trimmed id is found");
            _bootstrap.NewGame();
            Assert.That(_bootstrap.Game.Stage.Id, Is.EqualTo("quick"));
        }

        [Test]
        public void AStageIdUsedAfterPreparingThatIsNotInTheJsonFliesTheFirstStageAndSaysSo()
        {
            Assert.That(_bootstrap.Prepare(new List<string>()), Is.True);
            _bootstrap.UseStage(" nowhere ");
            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape(Log.Tag) + " no stage 'nowhere' in stages.json"));

            _bootstrap.NewGame();

            Assert.That(_bootstrap.Game.Stage.Id, Is.EqualTo(_bootstrap.Content.Stages.Stages[0].Id));
            Assert.That(_bootstrap.StageId, Is.EqualTo(_bootstrap.Content.Stages.Stages[0].Id));
            Assert.That(_bootstrap.Stage, Is.Not.Null);
        }

        [Test]
        public void DestroyingTheBootstrapDestroysTheStageItMade()
        {
            Assert.That(_bootstrap.Prepare(new List<string>()), Is.True);
            _bootstrap.NewGame();
            var stage = _bootstrap.Stage;

            // Edit Mode では Awake を通っていない物の OnDestroy が呼ばれないので、Play で Unity が呼ぶのと同じ口を直に呼ぶ。
            typeof(Bootstrap).GetMethod("OnDestroy", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(_bootstrap, null);

            Assert.That(stage == null, Is.True, "the stage left at the scene root was destroyed");
            Assert.That(_bootstrap.Stage, Is.Null);
        }

        [Test]
        public void NewGameAndTickNeedThePreparedContent()
        {
            Assert.Throws<System.InvalidOperationException>(() => _bootstrap.NewGame());
            Assert.Throws<System.InvalidOperationException>(() => _bootstrap.Tick(InputFrame.None));
        }

        [Test]
        public void ANewBootstrapHasNoLookOrCatalogsToSwapIn()
        {
            var look = _bootstrap.Look;
            Assert.That(look.Ship.IsSet || look.Aim.IsSet || look.LockMark.IsSet || look.Enemy.IsSet || look.BossPart.IsSet || look.Shot.IsSet
                || look.HomingShot.IsSet || look.EnemyShot.IsSet || look.Ring.IsSet || look.Guide.IsSet || look.Material.IsSet, Is.False);
            Assert.That(look.Entries, Is.Empty);
            Assert.That(_bootstrap.SoundCatalog, Is.Null);
            Assert.That(_bootstrap.MusicCatalog, Is.Null);
            Assert.That(_bootstrap.Host, Is.Null, "the kit host is prepared in Awake, not when the bootstrap is added");

            Assert.That(_bootstrap.Prepare(new List<string>()), Is.True);
            _bootstrap.NewGame();
            Assert.That(_bootstrap.Stage.Ship.Find(RailStage.BodyName).GetComponent<StandInTint>(), Is.Not.Null, "the ship is the stand-in triangle");
        }

        [Test]
        public void AShipPrefabSetOnTheBootstrapIsBuiltIntoTheStage()
        {
            var prefab = new GameObject("CustomShip");
            _made.Add(prefab);
            Set("_look._ship", prefab);
            Assert.That(_bootstrap.Prepare(new List<string>()), Is.True);

            _bootstrap.NewGame();

            Assert.That(_bootstrap.Look.Ship.Asset, Is.SameAs(prefab));
            Assert.That(_bootstrap.Stage.Ship.Find(RailStage.BodyName).GetComponent<StandInTint>(), Is.Null, "the ship is a copy of the prefab");
            Assert.That(_bootstrap.Stage.Guides[0].Find(RailStage.BodyName).GetComponent<StandInTint>(), Is.Not.Null, "the guides stay stand-ins");
        }

        [Test]
        public void UsedCatalogsAreKeptOnTheBootstrap()
        {
            var sounds = ScriptableObject.CreateInstance<SoundCatalog>();
            var music = ScriptableObject.CreateInstance<MusicCatalog>();
            _made.Add(sounds);
            _made.Add(music);

            _bootstrap.UseSounds(sounds);
            _bootstrap.UseMusic(music);

            var serialized = new SerializedObject(_bootstrap);
            Assert.That(serialized.FindProperty("_soundCatalog").objectReferenceValue, Is.SameAs(sounds), "the catalog is saved with the scene");
            Assert.That(serialized.FindProperty("_musicCatalog").objectReferenceValue, Is.SameAs(music));
            Assert.That(_bootstrap.SoundCatalog, Is.SameAs(sounds));
            Assert.That(_bootstrap.MusicCatalog, Is.SameAs(music));
        }

        [Test]
        public void SetSoundAndFeedbackFilesAreReadInsteadOfResources()
        {
            Set("_sounds", Text("custom-sounds", "{ \"sounds\": [ { \"key\": \"shot\", \"volume\": 0.25 } ] }"));
            Set("_feedback", Text("custom-feedback", "{ \"feedbacks\": [ { \"key\": \"won\", \"sound\": \"won\" } ] }"));
            var problems = new List<string>();

            var sounds = _bootstrap.ReadSounds(problems);
            var feedback = _bootstrap.ReadFeedback(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(sounds.Sounds, Has.Count.EqualTo(1));
            Assert.That(sounds.Find(SoundKeys.Shot).Volume, Is.EqualTo(0.25f));
            Assert.That(feedback.Feedbacks, Has.Count.EqualTo(1));
            Assert.That(feedback.Find(FeedbackKeys.Won).Sound, Is.EqualTo(SoundKeys.Won));
        }

        [TestCase("_sounds")]
        [TestCase("_feedback")]
        public void ASoundOrFeedbackFileThatCannotBeReadIsReportedAndPlaysNothing(string field)
        {
            Set(field, Text("broken" + field, "{ not json"));
            var problems = new List<string>();

            var sounds = _bootstrap.ReadSounds(problems);
            var feedback = _bootstrap.ReadFeedback(problems);

            Assert.That(problems, Has.Count.EqualTo(1), "only the set file is rejected");
            Assert.That(problems[0], Does.StartWith(Log.Tag));
            Assert.That(field == "_sounds" ? sounds.Sounds.Count : feedback.Feedbacks.Count, Is.Zero);
        }

        [Test]
        public void ASetTouchControlsFileIsUsedInsteadOfTheKitFile()
        {
            Assert.That(_bootstrap.ResolveTouchControls(), Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath)));

            var touch = Text("custom-touch", "{ \"sticks\": [], \"buttons\": [] }");
            Set("_touchControls", touch);

            Assert.That(_bootstrap.ResolveTouchControls(), Is.SameAs(touch));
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
    }
}

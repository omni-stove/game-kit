using System.Collections.Generic;
using System.Linq;
using Brawler.Core;
using Brawler.Runtime;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Brawler.Tests
{
    // 差し替えの欄はインスペクタで入れるものなので、テストでも SerializedObject から入れる。
    public sealed class BootstrapTests
    {
        private const string CustomStages = "{ \"lives\": 5, \"items\": [], \"stages\": [ { \"id\": \"pier\", \"sections\": [ "
            + "{ \"id\": \"dock\", \"right\": 10, \"waves\": [ { \"enemies\": [ { \"enemy\": \"boss\", \"x\": 8, \"z\": 1, \"boss\": true } ] } ] } ] } ] }";

        private const string CustomView = "{ \"cameraHeight\": 5, \"fieldOfView\": 50, \"hitPulse\": \"\" }";

        private readonly List<Object> _made = new List<Object>();
        private Bootstrap _bootstrap;
        private Stage _stage;

        [SetUp]
        public void SetUp()
        {
            // Edit Mode では AddComponent で Awake が走らないので、読み込みも音の用意もここでは起きない。
            _bootstrap = new GameObject("BrawlerBootstrapTest").AddComponent<Bootstrap>();
            _made.Add(_bootstrap.gameObject);

            // KitHost の部品は Edit Mode では消しても OnDestroy が走らず後に残るので、部品を確かめる BootstrapPlayTests の外では用意させない。
            var serialized = new SerializedObject(_bootstrap);
            serialized.FindProperty("_hostParts").intValue = (int)KitHostParts.None;
            serialized.ApplyModifiedPropertiesWithoutUndo();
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
            var view = _bootstrap.ReadView(problems);

            Assert.That(problems, Is.Empty);
            var fromResources = Bootstrap.LoadContentFromResources(new List<string>());
            Assert.That(content.Tuning.WalkSpeed, Is.EqualTo(fromResources.Tuning.WalkSpeed));
            Assert.That(content.Stages.Stages[0].Id, Is.EqualTo(fromResources.Stages.Stages[0].Id));
            Assert.That(content.Enemies.Enemies.Count, Is.EqualTo(fromResources.Enemies.Enemies.Count));
            Assert.That(view.FieldOfView, Is.EqualTo(ViewSpec.DefaultFieldOfView));
        }

        [Test]
        public void ASetTuningIsReadInsteadOfResources()
        {
            Set("_tuning", Text("custom-tuning", "{ \"walkSpeed\": 4.5, \"laneDepth\": 5 }"));
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Tuning.WalkSpeed, Is.EqualTo(4.5f));
            Assert.That(content.Tuning.LaneDepth, Is.EqualTo(5f));
            Assert.That(content.Stages.Stages[0].Id, Is.EqualTo("street"), "the stages still come from Resources");
        }

        [Test]
        public void SetStagesAreReadInsteadOfResources()
        {
            Set("_stages", Text("custom-stages", CustomStages));
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Stages.Lives, Is.EqualTo(5));
            Assert.That(content.Stages.Stages, Has.Count.EqualTo(1));
            Assert.That(content.Stages.Stages[0].Id, Is.EqualTo("pier"));
        }

        [Test]
        public void ASetViewIsReadInsteadOfResources()
        {
            Set("_view", Text("custom-view", CustomView));
            var problems = new List<string>();

            var view = _bootstrap.ReadView(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(view.CameraHeight, Is.EqualTo(5f));
            Assert.That(view.FieldOfView, Is.EqualTo(50f));
            Assert.That(view.HitPulse, Is.Empty, "an empty pulse sends no screen effect");
            Assert.That(view.SpecialPulse, Is.EqualTo(ViewSpec.DefaultSpecialPulse));
        }

        [TestCase("_tuning")]
        [TestCase("_moves")]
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
        public void AViewThatCannotBeReadFallsBackToTheDefaults()
        {
            Set("_view", Text("broken-view", "{ \"fieldOfView\": 0 }"));
            var problems = new List<string>();

            var view = _bootstrap.ReadView(problems);

            Assert.That(view, Is.SameAs(ViewSpec.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith(Log.Tag));
        }

        [Test]
        public void WithNoHitStopSetTheCoreDefaultsOrResourcesAreUsed()
        {
            var problems = new List<string>();

            var spec = _bootstrap.ReadHitStop(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(spec.Find(HitStopSpec.LightId), Is.Not.Null);
        }

        [Test]
        public void ASetHitStopIsReadAndABrokenOneFallsBack()
        {
            Set("_hitStop", Text("custom-hit-stop", "{ \"reason\": \"punch\", \"strengths\": [ { \"id\": \"light\", \"seconds\": 0.05, \"scale\": 0.1 } ] }"));
            var problems = new List<string>();
            var spec = _bootstrap.ReadHitStop(problems);
            Assert.That(problems, Is.Empty);
            Assert.That(spec.Reason, Is.EqualTo("punch"));

            Set("_hitStop", Text("broken-hit-stop", "{ not json"));
            spec = _bootstrap.ReadHitStop(problems);
            Assert.That(spec, Is.SameAs(HitStopSpec.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith(Log.Tag));
        }

        [Test]
        public void TheStageIsChosenByIdAndAnUnknownIdFallsBackToTheFirst()
        {
            var content = Content.Default;
            var problems = new List<string>();

            Assert.That(Bootstrap.ChooseStage(content, null, problems).Id, Is.EqualTo("street"));
            Assert.That(Bootstrap.ChooseStage(content, " ", problems).Id, Is.EqualTo("street"));
            Assert.That(Bootstrap.ChooseStage(content, " street ", problems).Id, Is.EqualTo("street"));
            Assert.That(problems, Is.Empty);

            Assert.That(Bootstrap.ChooseStage(content, "moon", problems).Id, Is.EqualTo("street"));
            Assert.That(problems, Is.EqualTo(new[] { "[Brawler] no stage has the id 'moon'; playing 'street' instead" }));
        }

        [Test]
        public void ANewBootstrapHasNoFilesSet()
        {
            var files = _bootstrap.Files;

            Assert.That(files.Names, Is.EqualTo(ResourcePaths.DataFiles));
            Assert.That(files.Names.Select(name => files[name]), Has.All.Null);
            Assert.That(_bootstrap.StageId, Is.Empty);
        }

        [Test]
        public void UsedFilesFillTheSlotsAndAreReadInsteadOfResources()
        {
            var stages = Text("used-stages", CustomStages);
            var view = Text("used-view", CustomView);
            var input = Text("used-input", Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);

            _bootstrap.Use(ResourcePaths.NewFiles()
                .Set(ResourcePaths.StagesFile, stages)
                .Set(ResourcePaths.ViewFile, view)
                .Set(ResourcePaths.InputActionsFile, input));
            _bootstrap.UseStage("pier");

            var serialized = new SerializedObject(_bootstrap);
            Assert.That(serialized.FindProperty("_stages._asset").objectReferenceValue, Is.SameAs(stages), "the slot is saved with the scene");
            Assert.That(serialized.FindProperty("_stageId").stringValue, Is.EqualTo("pier"));
            Assert.That(_bootstrap.Files[ResourcePaths.ViewFile], Is.SameAs(view));
            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.Null);
            Assert.That(_bootstrap.ResolveInputActions(), Is.SameAs(input));
            var problems = new List<string>();
            var content = _bootstrap.ReadContent(problems);
            Assert.That(problems, Is.Empty);
            Assert.That(Bootstrap.ChooseStage(content, _bootstrap.StageId, problems).Id, Is.EqualTo("pier"));
            Assert.That(_bootstrap.ReadView(problems).CameraHeight, Is.EqualTo(5f));
        }

        [Test]
        public void UsingNoFilesEmptiesTheSlots()
        {
            Set("_tuning", Text("custom-tuning", "{ \"walkSpeed\": 4.5 }"));

            _bootstrap.Use(ResourcePaths.NewFiles());

            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.Null);
            Assert.That(_bootstrap.ReadContent(new List<string>()).Tuning.WalkSpeed, Is.EqualTo(Bootstrap.LoadContentFromResources(new List<string>()).Tuning.WalkSpeed));
            Assert.Throws<System.ArgumentNullException>(() => _bootstrap.Use(null));
        }

        [Test]
        public void ASetMissingAKitFileNameIsRefusedWithoutChangingTheSlots()
        {
            var tuning = Text("kept-tuning", "{ \"walkSpeed\": 4.5 }");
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
            Assert.That(files[ResourcePaths.MovesFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.MovesPath)));
            Assert.That(files[ResourcePaths.EnemiesFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.EnemiesPath)));
            Assert.That(files[ResourcePaths.StagesFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.StagesPath)));
            Assert.That(files[ResourcePaths.ViewFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.ViewPath)));
            Assert.That(files[ResourcePaths.InputActionsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath)));
            Assert.That(files[ResourcePaths.SoundsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.SoundsPath)));
            Assert.That(files[ResourcePaths.FeedbackFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.FeedbackPath)));

            var missing = ResourcePaths.FilesIn("BrawlerNoSuchFolder");
            Assert.That(missing.Names.Select(name => missing[name]), Has.All.Null);
            Assert.Throws<System.ArgumentException>(() => ResourcePaths.FilesIn(" "));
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
        public void ANewBootstrapHasNoLookOrCatalogsToSwapIn()
        {
            var look = _bootstrap.Look;
            Assert.That(look.Ground.IsSet || look.Backdrop.IsSet || look.Player.IsSet || look.Enemy.IsSet || look.Prop.IsSet || look.Item.IsSet
                || look.HealthBar.IsSet || look.Material.IsSet, Is.False);
            Assert.That(look.Enemies, Is.Empty);
            Assert.That(look.Items, Is.Empty);
            Assert.That(_bootstrap.SoundCatalog, Is.Null);
            Assert.That(_bootstrap.MusicCatalog, Is.Null);
            Assert.That(_bootstrap.Sounds, Is.Null, "the sound player is prepared in Awake");

            _stage = Stage.Create(MakeGame(), _bootstrap.Look);
            Assert.That(_stage.Player.Find(Stage.BodyName).GetComponent<StandInTint>(), Is.Not.Null, "the player is the stand-in capsule");
        }

        [Test]
        public void APlayerPrefabSetOnTheBootstrapIsBuiltIntoTheStage()
        {
            var prefab = new GameObject("CustomPlayer");
            _made.Add(prefab);
            Set("_look._player", prefab);

            _stage = Stage.Create(MakeGame(), _bootstrap.Look);

            Assert.That(_bootstrap.Look.Player.Asset, Is.SameAs(prefab));
            Assert.That(_stage.Player.Find(Stage.BodyName).GetComponent<StandInTint>(), Is.Null, "the player is a copy of the prefab");
            Assert.That(_stage.Ground.Find(Stage.BodyName).GetComponent<StandInTint>(), Is.Not.Null, "the ground stays a stand-in");
        }

        [Test]
        public void WithNoSoundsSetTheKitSoundsNameEveryKey()
        {
            var spec = _bootstrap.ReadSounds();

            Assert.That(spec.Sounds.Select(s => s.Key), Is.EquivalentTo(SoundKeys.All));
        }

        [Test]
        public void SetSoundsAreReadAndBrokenOnesPlayNothingExtra()
        {
            Set("_sounds", Text("custom-sounds", "{ \"sounds\": [ { \"key\": \"hit\", \"clips\": [ \"punch\" ] } ] }"));
            var spec = _bootstrap.ReadSounds();
            Assert.That(spec.Sounds, Has.Count.EqualTo(1));
            Assert.That(spec.Find(SoundKeys.Hit).Clips, Is.EqualTo(new[] { "punch" }));

            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("broken-sounds"));
            Set("_sounds", Text("broken-sounds", "{ not json"));
            Assert.That(_bootstrap.ReadSounds().Sounds, Is.Empty);
        }

        [Test]
        public void WithNoFeedbackSetOnlyTheBigEventsRumbleAndPlayTheirOwnSound()
        {
            var spec = _bootstrap.ReadFeedback();

            Assert.That(spec.Feedbacks.Select(f => f.Key), Is.EquivalentTo(new[] { SoundKeys.Special, SoundKeys.LifeLost, SoundKeys.Won, SoundKeys.Lost }));
            foreach (var entry in spec.Feedbacks)
            {
                Assert.That(entry.Sound, Is.EqualTo(entry.Key), entry.Key);
                Assert.That(entry.HasRumble, Is.True, entry.Key);
                Assert.That(entry.HasHitStop, Is.False, entry.Key + ": the game's own hit stop slows the time");
            }
        }

        [Test]
        public void SetFeedbackIsReadAndABrokenOneRumblesNothing()
        {
            Set("_feedback", Text("custom-feedback", "{ \"feedbacks\": [ { \"key\": \"won\", \"sound\": \"won\" } ] }"));
            Assert.That(_bootstrap.ReadFeedback().Feedbacks, Has.Count.EqualTo(1));

            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("broken-feedback"));
            Set("_feedback", Text("broken-feedback", "{ not json"));
            Assert.That(_bootstrap.ReadFeedback().Feedbacks, Is.Empty);
        }

        [Test]
        public void WithNoTouchControlsSetTheKitLayoutIsUsed()
        {
            Assert.That(_bootstrap.ResolveTouchControls(), Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath)));

            var touch = Text("custom-touch", "{ \"sticks\": [], \"buttons\": [] }");
            Set("_touchControls", touch);
            Assert.That(_bootstrap.ResolveTouchControls(), Is.SameAs(touch));
        }

        [TestCase(Outcome.None, MusicCue.Match)]
        [TestCase(Outcome.Won, MusicCue.Victory)]
        [TestCase(Outcome.Lost, MusicCue.Defeat)]
        public void EachOutcomeHasItsOwnMusic(Outcome outcome, MusicCue cue)
        {
            Assert.That(Bootstrap.MusicCueFor(outcome), Is.EqualTo(cue));
        }

        [Test]
        public void NewGameBeforeAwakeIsRefused()
        {
            Assert.Throws<System.InvalidOperationException>(() => _bootstrap.NewGame());
            Assert.That(_bootstrap.IsReady, Is.False);
        }

        [Test]
        public void TheFirstGameStartsInStartSoAListenerAddedAfterAwakeHearsIt()
        {
            var camera = new GameObject("BrawlerBootstrapTestCamera").AddComponent<Camera>();
            _made.Add(camera.gameObject);
            _bootstrap.Wire(camera);
            var started = new List<Game>();

            try
            {
                Invoke("Awake");
                Assert.That(_bootstrap.Game, Is.Null, "Awake only reads the data");
                Assert.That(_bootstrap.Controls, Is.Not.Null);

                _bootstrap.GameStarted += started.Add;
                Invoke("Start");

                Assert.That(started, Has.Count.EqualTo(1));
                Assert.That(started[0], Is.SameAs(_bootstrap.Game));
                Assert.That(_bootstrap.IsReady, Is.True);
            }
            finally
            {
                if (_bootstrap.Stage != null)
                {
                    _made.Add(_bootstrap.Stage.gameObject);
                }

                _bootstrap.Controls?.Dispose();
            }
        }

        private void Invoke(string message)
        {
            typeof(Bootstrap).GetMethod(message, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(_bootstrap, null);
        }

        private static Game MakeGame()
        {
            return new Game(Content.Default, "street", new HitStop(HitStopSpec.Default, new TimeScaleArbitration()), SlowMotion.On, false);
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

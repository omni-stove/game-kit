using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shmup.Core;
using Shmup.Runtime;
using UnityEditor;
using UnityEngine;
using DataFileSet = GameKit.Runtime.DataFileSet;
using MusicCatalog = GameKit.Runtime.MusicCatalog;
using SoundCatalog = GameKit.Runtime.SoundCatalog;
using Object = UnityEngine.Object;

namespace Shmup.Tests
{
    // 差し替えの欄はインスペクタで入れるものなので、テストでも SerializedObject から入れる。
    public sealed class BootstrapTests
    {
        private const string CustomStage = "{ \"spawns\": [ { \"at\": 0.5, \"enemyId\": \"drone\", \"path\": [[100, 460], [100, 300]] } ], "
            + "\"boss\": { \"at\": 1, \"enemyId\": \"core\", \"path\": [[192, 520], [192, 340]] } }";

        private readonly List<Object> _made = new List<Object>();
        private Bootstrap _bootstrap;

        [SetUp]
        public void SetUp()
        {
            // Edit Mode では AddComponent で Awake が走らないので、読み込みも音の用意もここでは起きない。
            _bootstrap = new GameObject("ShmupBootstrapTest").AddComponent<Bootstrap>();
            _made.Add(_bootstrap.gameObject);
        }

        [TearDown]
        public void TearDown()
        {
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
            Assert.That(content, Is.Not.SameAs(Content.Default), "the kit files were read, not replaced by the defaults");
            var fromResources = Bootstrap.LoadContentFromResources(new List<string>());
            Assert.That(content.Spec.MoveSpeed, Is.EqualTo(fromResources.Spec.MoveSpeed));
            Assert.That(content.Stage.Spawns.Count, Is.EqualTo(fromResources.Stage.Spawns.Count));
            Assert.That(content.Stage.Boss.EnemyId, Is.EqualTo(fromResources.Stage.Boss.EnemyId));
        }

        [Test]
        public void ASetTuningIsReadInsteadOfResources()
        {
            Set("_tuning", Text("custom-tuning", "{ \"lives\": 7, \"moveSpeed\": 300 }"));
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Spec.Lives, Is.EqualTo(7));
            Assert.That(content.Spec.MoveSpeed, Is.EqualTo(300f));
            Assert.That(content.Stage.Spawns.Count, Is.EqualTo(11), "the stage still comes from Resources");
        }

        [Test]
        public void ASetStageIsReadInsteadOfResources()
        {
            Set("_stage", Text("custom-stage", CustomStage));
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Stage.Spawns.Count, Is.EqualTo(1));
            Assert.That(content.Stage.Spawns[0].EnemyId, Is.EqualTo("drone"));
        }

        [TestCase("_tuning")]
        [TestCase("_patterns")]
        [TestCase("_enemies")]
        [TestCase("_stage")]
        public void ASetReferenceThatCannotBeReadIsReportedWithoutLookingInResources(string field)
        {
            Set(field, Text("broken" + field, "{ not json"));
            var problems = new List<string>();

            _bootstrap.ReadContent(problems);

            Assert.That(problems, Has.Count.EqualTo(1), "only the set file is rejected");
            Assert.That(problems[0], Does.StartWith(Log.Tag));
            Assert.That(problems[0], Does.Contain("broken" + field));
            Assert.That(problems[0], Does.Not.Contain("Resources/"));
        }

        [Test]
        public void TheKitFeedbackReadsWithoutProblemsAndHasEveryKey()
        {
            var problems = new List<string>();

            var feedback = _bootstrap.ReadFeedback(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(feedback.Feedbacks.Select(f => f.Key), Is.EquivalentTo(FeedbackKeys.All));
            Assert.That(feedback.Feedbacks.Where(f => f.HasScreenEffect), Is.Empty, "the kit has no screen effects to play them on");
        }

        [TestCase(FeedbackKeys.PlayerHit, SoundKeys.PlayerHit)]
        [TestCase(FeedbackKeys.Bomb, SoundKeys.Bomb)]
        [TestCase(FeedbackKeys.EnemyKilled, SoundKeys.EnemyDown)]
        [TestCase(FeedbackKeys.BossAppeared, SoundKeys.BossAppeared)]
        [TestCase(FeedbackKeys.BossPhaseChanged, SoundKeys.PhaseChanged)]
        [TestCase(FeedbackKeys.Won, SoundKeys.Won)]
        [TestCase(FeedbackKeys.Lost, SoundKeys.Lost)]
        public void EachKitFeedbackPlaysTheSoundOfTheSameEvent(string feedbackKey, string soundKey)
        {
            var feedback = _bootstrap.ReadFeedback(new List<string>());

            Assert.That(feedback.Find(feedbackKey).Sound, Is.EqualTo(soundKey));
        }

        [Test]
        public void TheKitSoundsReadWithoutProblemsAndHaveEveryKey()
        {
            var problems = new List<string>();

            var sounds = _bootstrap.ReadSounds(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(sounds.Sounds.Select(s => s.Key), Is.EquivalentTo(SoundKeys.All));
            Assert.That(sounds.Sounds.Select(s => s.Clips.Single()), Is.EquivalentTo(SoundKeys.All), "each key plays the catalog clip of the same id");
        }

        [Test]
        public void SoundsThatComeInRunsAreThinnedAndCapped()
        {
            var sounds = _bootstrap.ReadSounds(new List<string>());

            foreach (var key in new[] { SoundKeys.EnemyDown, SoundKeys.PhaseChanged })
            {
                var entry = sounds.Find(key);
                Assert.That(entry.MinIntervalSeconds, Is.GreaterThan(0f).And.LessThanOrEqualTo(0.2f), key);
                Assert.That(entry.HasVoiceLimit, Is.True, key);
                Assert.That(entry.MaxVoices, Is.LessThan(sounds.MaxVoices), key);
            }

            Assert.That(sounds.Find(SoundKeys.PlayerHit).Priority, Is.GreaterThan(sounds.Find(SoundKeys.EnemyDown).Priority), "a hit is not cut off by kills");
        }

        [Test]
        public void ASetSoundsFileIsReadAndABrokenOnePlaysNoRows()
        {
            Set("_soundTuning", Text("custom-sounds", "{ \"sounds\": [ { \"key\": \"bomb\", \"volume\": 0.5 } ] }"));
            var problems = new List<string>();

            var sounds = _bootstrap.ReadSounds(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(sounds.Sounds.Single().Volume, Is.EqualTo(0.5f));

            Set("_soundTuning", Text("broken-sounds", "{ \"sounds\": [ { \"volume\": 0.5 } ] }"));

            var broken = _bootstrap.ReadSounds(problems);

            Assert.That(broken.Sounds, Is.Empty);
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith(Log.Tag).And.Contain("broken-sounds"));
        }

        [Test]
        public void TheKitTouchControlsDriveTheKitControls()
        {
            var touch = _bootstrap.ResolveTouchControls();

            Assert.That(touch, Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath)));
            var spec = GameKit.Core.TouchControlsJson.Parse(touch.text, touch.name);
            using (var controls = Controls.Load(_bootstrap.ResolveInputActions().text))
            {
                foreach (var action in spec.Sticks.Select(s => s.Action).Concat(spec.Buttons.Select(b => b.Action)))
                {
                    var found = controls.Actions.FindAction(action);
                    Assert.That(found, Is.Not.Null, action);
                    Assert.That(found.actionMap.name, Is.EqualTo(InputActions.MapName), action);
                }

                Assert.That(spec.Sticks.Select(s => s.Action), Is.EqualTo(new[] { InputActions.MapName + "/" + InputActions.Move }));
                Assert.That(
                    spec.Buttons.Select(b => b.Action.Substring(InputActions.MapName.Length + 1)),
                    Is.EquivalentTo(new[] { InputActions.Shot, InputActions.Focus, InputActions.Bomb, InputActions.Restart, InputActions.Pause }),
                    "every button of the kit can be pressed on a touch screen");
            }
        }

        [Test]
        public void SetTouchControlsAreUsedInsteadOfTheKitFile()
        {
            var touch = Text("custom-touch", "{ \"sticks\": [], \"buttons\": [] }");
            Set("_touchControls", touch);

            Assert.That(_bootstrap.ResolveTouchControls(), Is.SameAs(touch));
        }

        [Test]
        public void ASetFeedbackIsReadAndABrokenOnePlaysNothing()
        {
            Set("_feedback", Text("custom-feedback", "{ \"feedbacks\": [ { \"key\": \"bomb\", \"hitStop\": \"heavy\" } ] }"));
            var problems = new List<string>();

            var feedback = _bootstrap.ReadFeedback(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(feedback.Feedbacks.Single().HitStop, Is.EqualTo("heavy"));

            Set("_feedback", Text("broken-feedback", "{ \"feedbacks\": [ { \"hitStop\": \"heavy\" } ] }"));

            var broken = _bootstrap.ReadFeedback(problems);

            Assert.That(broken.Feedbacks, Is.Empty);
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith(Log.Tag).And.Contain("broken-feedback"));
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
            var tuning = Text("used-tuning", "{ \"lives\": 7 }");
            var stage = Text("used-stage", CustomStage);
            var input = Text("used-input", Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);
            var feedback = Text("used-feedback", "{ \"feedbacks\": [] }");
            var sounds = Text("used-sounds", "{ \"sounds\": [] }");
            var touch = Text("used-touch", "{ \"sticks\": [], \"buttons\": [] }");

            _bootstrap.Use(ResourcePaths.NewFiles()
                .Set(ResourcePaths.TuningFile, tuning)
                .Set(ResourcePaths.StageFile, stage)
                .Set(ResourcePaths.InputActionsFile, input)
                .Set(ResourcePaths.FeedbackFile, feedback)
                .Set(ResourcePaths.SoundsFile, sounds)
                .Set(ResourcePaths.TouchControlsFile, touch));

            var serialized = new SerializedObject(_bootstrap);
            Assert.That(serialized.FindProperty("_stage._asset").objectReferenceValue, Is.SameAs(stage), "the slot is saved with the scene");
            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.SameAs(tuning));
            Assert.That(_bootstrap.Files[ResourcePaths.PatternsFile], Is.Null);
            Assert.That(_bootstrap.ResolveInputActions(), Is.SameAs(input));
            Assert.That(_bootstrap.Files[ResourcePaths.FeedbackFile], Is.SameAs(feedback));
            Assert.That(_bootstrap.Files[ResourcePaths.SoundsFile], Is.SameAs(sounds));
            Assert.That(_bootstrap.ResolveTouchControls(), Is.SameAs(touch));
            var problems = new List<string>();
            Assert.That(_bootstrap.ReadFeedback(problems).Feedbacks, Is.Empty);
            Assert.That(_bootstrap.ReadSounds(problems).Sounds, Is.Empty);
            var content = _bootstrap.ReadContent(problems);
            Assert.That(problems, Is.Empty);
            Assert.That(content.Spec.Lives, Is.EqualTo(7));
            Assert.That(content.Stage.Spawns.Count, Is.EqualTo(1));
        }

        [Test]
        public void UsingNoFilesEmptiesTheSlots()
        {
            Set("_tuning", Text("custom-tuning", "{ \"lives\": 7 }"));

            _bootstrap.Use(ResourcePaths.NewFiles());

            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.Null);
            Assert.That(_bootstrap.ReadContent(new List<string>()).Spec.Lives, Is.EqualTo(Bootstrap.LoadContentFromResources(new List<string>()).Spec.Lives));
            Assert.Throws<System.ArgumentNullException>(() => _bootstrap.Use(null));
        }

        [Test]
        public void ASetMissingAKitFileNameIsRefusedWithoutChangingTheSlots()
        {
            var tuning = Text("kept-tuning", "{ \"lives\": 7 }");
            Set("_tuning", tuning);
            var fewer = new DataFileSet(new[] { ResourcePaths.TuningFile, ResourcePaths.StageFile }).Set(ResourcePaths.TuningFile, Text("other", "{}"));

            Assert.Throws<System.ArgumentException>(() => _bootstrap.Use(fewer));
            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.SameAs(tuning));
        }

        [Test]
        public void FilesFromAResourcesFolderAreFoundByTheKitFileNames()
        {
            var files = ResourcePaths.FilesIn(ResourcePaths.Folder + "/");

            Assert.That(files[ResourcePaths.TuningFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.TuningPath)));
            Assert.That(files[ResourcePaths.PatternsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.PatternsPath)));
            Assert.That(files[ResourcePaths.EnemiesFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.EnemiesPath)));
            Assert.That(files[ResourcePaths.StageFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.StagePath)));
            Assert.That(files[ResourcePaths.InputActionsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath)));
            Assert.That(files[ResourcePaths.FeedbackFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.FeedbackPath)));
            Assert.That(files[ResourcePaths.SoundsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.SoundsPath)));
            Assert.That(files[ResourcePaths.TouchControlsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath)));
            Assert.That(files.Names.Select(name => files[name]), Has.All.Not.Null, "every kit file is in Resources/Shmup");

            var missing = ResourcePaths.FilesIn("ShmupNoSuchFolder");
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
            Assert.That(look.Field.IsSet || look.Material.IsSet, Is.False);
            Assert.That(look.Entries, Is.Empty);

            Assert.That(_bootstrap.SoundCatalog, Is.Null);
            Assert.That(_bootstrap.MusicCatalog, Is.Null);
            Assert.That(_bootstrap.Host, Is.Null, "the kit host is added when the bootstrap is prepared");
            Assert.That(_bootstrap.Sounds, Is.Null);
            Assert.That(_bootstrap.Feedback, Is.Null);
            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(_bootstrap.TogglePause(), Is.False);
        }

        [Test]
        public void AFieldPrefabSetOnTheBootstrapIsKeptInItsLook()
        {
            var prefab = new GameObject("CustomField");
            _made.Add(prefab);

            Set("_look._field", prefab);

            Assert.That(_bootstrap.Look.Field.Asset, Is.SameAs(prefab));
            Assert.That(_bootstrap.Look.Material.IsSet, Is.False);
        }

        [Test]
        public void CatalogsSetOnTheBootstrapAreSavedWithTheScene()
        {
            var sounds = ScriptableObject.CreateInstance<SoundCatalog>();
            var music = ScriptableObject.CreateInstance<MusicCatalog>();
            _made.Add(sounds);
            _made.Add(music);

            _bootstrap.SoundCatalog = sounds;
            _bootstrap.MusicCatalog = music;

            var serialized = new SerializedObject(_bootstrap);
            Assert.That(serialized.FindProperty("_soundCatalog").objectReferenceValue, Is.SameAs(sounds));
            Assert.That(serialized.FindProperty("_musicCatalog").objectReferenceValue, Is.SameAs(music));
        }

        [Test]
        public void NothingIsPlayedBeforeAwake()
        {
            Assert.That(_bootstrap.IsReady, Is.False);
            Assert.That(_bootstrap.Game, Is.Null);
            Assert.That(_bootstrap.Field, Is.Null);
            Assert.Throws<System.InvalidOperationException>(() => _bootstrap.NewGame());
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

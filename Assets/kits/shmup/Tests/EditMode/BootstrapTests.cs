using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shmup.Core;
using Shmup.Runtime;
using UnityEditor;
using UnityEngine;
using DataFileSet = GameKit.Runtime.DataFileSet;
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

            _bootstrap.Use(ResourcePaths.NewFiles()
                .Set(ResourcePaths.TuningFile, tuning)
                .Set(ResourcePaths.StageFile, stage)
                .Set(ResourcePaths.InputActionsFile, input)
                .Set(ResourcePaths.FeedbackFile, feedback));

            var serialized = new SerializedObject(_bootstrap);
            Assert.That(serialized.FindProperty("_stage._asset").objectReferenceValue, Is.SameAs(stage), "the slot is saved with the scene");
            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.SameAs(tuning));
            Assert.That(_bootstrap.Files[ResourcePaths.PatternsFile], Is.Null);
            Assert.That(_bootstrap.ResolveInputActions(), Is.SameAs(input));
            Assert.That(_bootstrap.Files[ResourcePaths.FeedbackFile], Is.SameAs(feedback));
            var problems = new List<string>();
            Assert.That(_bootstrap.ReadFeedback(problems).Feedbacks, Is.Empty);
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
        public void ANewBootstrapHasNoLookOrSoundsToSwapIn()
        {
            var look = _bootstrap.Look;
            Assert.That(look.Field.IsSet || look.Material.IsSet, Is.False);
            Assert.That(look.Entries, Is.Empty);

            var sounds = _bootstrap.Sounds;
            Assert.That(sounds.PlayerHit.IsSet || sounds.Bomb.IsSet || sounds.EnemyDown.IsSet || sounds.BossAppeared.IsSet
                || sounds.PhaseChanged.IsSet || sounds.Won.IsSet || sounds.Lost.IsSet, Is.False);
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
        public void AClipSetOnTheBootstrapIsKeptForItsCueOnly()
        {
            var clip = AudioClip.Create("CustomBomb", 1, 1, 44100, false);
            _made.Add(clip);

            Set("_sounds._bomb", clip);

            Assert.That(_bootstrap.Sounds.Bomb.Asset, Is.SameAs(clip));
            Assert.That(_bootstrap.Sounds.PlayerHit.IsSet, Is.False);
            Assert.That(_bootstrap.Sounds.Won.IsSet, Is.False);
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

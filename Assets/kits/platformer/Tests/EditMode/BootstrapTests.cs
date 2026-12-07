using System.Collections.Generic;
using NUnit.Framework;
using Platformer.Core;
using Platformer.Runtime;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Platformer.Tests
{
    // 差し替えの欄はインスペクタで入れるものなので、テストでも SerializedObject から入れる。
    public sealed class BootstrapTests
    {
        private const string CustomAbilities = "{ \"abilities\": [ { \"id\": \"dash\" }, { \"id\": \"double-jump\" }, { \"id\": \"wall-jump\" }, { \"id\": \"glide\" } ] }";

        private readonly List<Object> _made = new List<Object>();
        private Bootstrap _bootstrap;

        [SetUp]
        public void SetUp()
        {
            // Edit Mode では AddComponent で Awake が走らないので、読み込みも音の用意もここでは起きない。
            _bootstrap = new GameObject("PlatformerBootstrapTest").AddComponent<Bootstrap>();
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
            Assert.That(content.Spec.RunSpeed, Is.EqualTo(fromResources.Spec.RunSpeed));
            Assert.That(content.Spec.CameraHeight, Is.EqualTo(fromResources.Spec.CameraHeight));
            Assert.That(content.Map.Rooms.Count, Is.EqualTo(fromResources.Map.Rooms.Count));
            Assert.That(content.Map.StartRoom, Is.EqualTo(fromResources.Map.StartRoom));
        }

        [Test]
        public void ASetTuningIsReadInsteadOfResources()
        {
            Set("_tuning", Text("custom-tuning", "{ \"runSpeed\": 5, \"cameraHeight\": 9 }"));
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Spec.RunSpeed, Is.EqualTo(5f));
            Assert.That(content.Spec.CameraHeight, Is.EqualTo(9f));
            Assert.That(content.Map.Rooms.Count, Is.EqualTo(Bootstrap.LoadContentFromResources(new List<string>()).Map.Rooms.Count), "the rooms still come from Resources");
        }

        [Test]
        public void ASetAbilitiesFileIsReadInsteadOfResources()
        {
            Set("_abilities", Text("custom-abilities", CustomAbilities));
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Abilities.Find("glide"), Is.Not.Null);
        }

        [TestCase("_tuning")]
        [TestCase("_abilities")]
        [TestCase("_enemies")]
        [TestCase("_behaviors")]
        [TestCase("_rooms")]
        public void ASetReferenceThatCannotBeReadIsReportedWithoutLookingInResources(string field)
        {
            Set(field, Text("broken" + field, "{ not json"));
            var problems = new List<string>();

            _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Not.Empty);
            Assert.That(problems[0], Does.StartWith(Log.Tag));
            Assert.That(problems[0], Does.Contain("broken" + field));
            Assert.That(problems[0], Does.Not.Contain("Resources/"));
        }

        [Test]
        public void ANewBootstrapHasNoFilesSet()
        {
            var files = _bootstrap.Files;

            Assert.That(new Object[] { files.Tuning, files.Abilities, files.Enemies, files.Behaviors, files.Rooms, files.InputActions }, Has.All.Null);
        }

        [Test]
        public void UsedFilesFillTheSlotsAndAreReadInsteadOfResources()
        {
            var tuning = Text("used-tuning", "{ \"runSpeed\": 5 }");
            var abilities = Text("used-abilities", CustomAbilities);
            var input = Text("used-input", Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);

            _bootstrap.Use(new Files { Tuning = tuning, Abilities = abilities, InputActions = input });

            var serialized = new SerializedObject(_bootstrap);
            Assert.That(serialized.FindProperty("_abilities._asset").objectReferenceValue, Is.SameAs(abilities), "the slot is saved with the scene");
            Assert.That(_bootstrap.Files.Tuning, Is.SameAs(tuning));
            Assert.That(_bootstrap.Files.Rooms, Is.Null);
            Assert.That(_bootstrap.ResolveInputActions(), Is.SameAs(input));
            var problems = new List<string>();
            var content = _bootstrap.ReadContent(problems);
            Assert.That(problems, Is.Empty);
            Assert.That(content.Spec.RunSpeed, Is.EqualTo(5f));
            Assert.That(content.Abilities.Find("glide"), Is.Not.Null);
        }

        [Test]
        public void UsingNoFilesEmptiesTheSlots()
        {
            Set("_tuning", Text("custom-tuning", "{ \"runSpeed\": 5 }"));

            _bootstrap.Use(new Files());

            Assert.That(_bootstrap.Files.Tuning, Is.Null);
            Assert.That(
                _bootstrap.ReadContent(new List<string>()).Spec.RunSpeed,
                Is.EqualTo(Bootstrap.LoadContentFromResources(new List<string>()).Spec.RunSpeed));
            Assert.Throws<System.ArgumentNullException>(() => _bootstrap.Use(null));
        }

        [Test]
        public void FilesFromAResourcesFolderAreFoundByTheKitFileNames()
        {
            var files = Files.FromResources(ResourcePaths.Folder + "/");

            Assert.That(files.Tuning, Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.TuningPath)));
            Assert.That(files.Abilities, Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.AbilitiesPath)));
            Assert.That(files.Enemies, Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.EnemiesPath)));
            Assert.That(files.Behaviors, Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.BehaviorsPath)));
            Assert.That(files.Rooms, Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.RoomsPath)));
            Assert.That(files.InputActions, Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath)));

            var missing = Files.FromResources("PlatformerNoSuchFolder");
            Assert.That(
                new Object[] { missing.Tuning, missing.Abilities, missing.Enemies, missing.Behaviors, missing.Rooms, missing.InputActions },
                Has.All.Null);
            Assert.Throws<System.ArgumentException>(() => Files.FromResources(" "));
            Assert.Throws<System.ArgumentException>(() => Files.FromResources(null));
            Assert.That(Files.FromResources(ResourcePaths.Folder + "\\").Rooms, Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.RoomsPath)));
        }

        [Test]
        public void AnEmptySlotIsReportedByItsKitResourcePath()
        {
            var problems = new List<string>();

            Bootstrap.LoadContent(null, null, null, null, null, problems);

            Assert.That(problems, Has.Member("[Platformer] no 'Resources/Platformer/tuning.json' was found; using the built-in defaults"));
            Assert.That(problems, Has.Member("[Platformer] no 'Resources/Platformer/rooms.json' was found; using the built-in defaults"));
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
            Assert.That(
                look.Solid.IsSet || look.Platform.IsSet || look.Spike.IsSet || look.Player.IsSet || look.SavePoint.IsSet
                || look.Shot.IsSet || look.Attack.IsSet || look.Material.IsSet,
                Is.False);
            Assert.That(look.Entries, Is.Empty);

            var sounds = _bootstrap.Sounds;
            Assert.That(
                sounds.Attack.IsSet || sounds.PlayerHurt.IsSet || sounds.EnemyHit.IsSet || sounds.EnemyDown.IsSet || sounds.EnemyShot.IsSet
                || sounds.AbilityGained.IsSet || sounds.Saved.IsSet || sounds.RoomEntered.IsSet || sounds.Won.IsSet || sounds.Lost.IsSet,
                Is.False);
        }

        [Test]
        public void APlayerPrefabSetOnTheBootstrapIsKeptInItsLook()
        {
            var prefab = new GameObject("CustomPlayer");
            _made.Add(prefab);

            Set("_look._player", prefab);

            Assert.That(_bootstrap.Look.Player.Asset, Is.SameAs(prefab));
            Assert.That(_bootstrap.Look.Solid.IsSet, Is.False);
        }

        [Test]
        public void AClipSetOnTheBootstrapIsKeptForItsCueOnly()
        {
            var clip = AudioClip.Create("CustomSaved", 1, 1, 44100, false);
            _made.Add(clip);

            Set("_sounds._saved", clip);

            Assert.That(_bootstrap.Sounds.Saved.Asset, Is.SameAs(clip));
            Assert.That(_bootstrap.Sounds.Attack.IsSet, Is.False);
            Assert.That(_bootstrap.Sounds.Won.IsSet, Is.False);
        }

        [Test]
        public void NothingIsPlayedBeforeAwake()
        {
            Assert.That(_bootstrap.IsReady, Is.False);
            Assert.That(_bootstrap.Game, Is.Null);
            Assert.That(_bootstrap.Stage, Is.Null);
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

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Platformer.Core;
using Platformer.Runtime;
using UnityEditor;
using UnityEngine;
using DataFileSet = GameKit.Runtime.DataFileSet;
using Object = UnityEngine.Object;
using Progress = Platformer.Core.Progress;

namespace Platformer.Tests
{
    // 差し替えの欄はインスペクタで入れるものなので、テストでも SerializedObject から入れる。
    public sealed class BootstrapTests
    {
        private const string CustomAbilities = "{ \"abilities\": [ { \"id\": \"dash\" }, { \"id\": \"double-jump\" }, { \"id\": \"wall-jump\" }, { \"id\": \"glide\" } ] }";

        private static readonly string[] _wonOnly = { FeedbackKeys.Won };
        private static readonly string[] _kitMap = { InputActions.MapName };

        private readonly List<Object> _made = new List<Object>();
        private Bootstrap _bootstrap;
        private SlotStorage _saves;
        private float _timeScale;

        [SetUp]
        public void SetUp()
        {
            _timeScale = Time.timeScale;

            // Edit Mode では AddComponent で Awake が走らないので、読み込みも音の用意もここでは起きない。
            _bootstrap = new GameObject("PlatformerBootstrapTest").AddComponent<Bootstrap>();
            _made.Add(_bootstrap.gameObject);

            // テストが遊ぶ人のセーブを読み書きしないよう、Awake が FileSaveStorage を作る前に置き場を入れる。
            _saves = new SlotStorage();
            _bootstrap.UseSaves(_saves);
        }

        [TearDown]
        public void TearDown()
        {
            if (_bootstrap != null)
            {
                _bootstrap.ClosePause();
                ReleaseHost(_bootstrap.Host);
                if (_bootstrap.Stage != null)
                {
                    Object.DestroyImmediate(_bootstrap.Stage.gameObject);
                }

                if (_bootstrap.GhostView != null)
                {
                    Object.DestroyImmediate(_bootstrap.GhostView.gameObject);
                }

                _bootstrap.Controls?.Dispose();
            }

            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
            Time.timeScale = _timeScale;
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

            Assert.That(files.Names, Is.EqualTo(ResourcePaths.DataFiles));
            Assert.That(files.Names.Select(name => files[name]), Has.All.Null);
        }

        [Test]
        public void UsedFilesFillTheSlotsAndAreReadInsteadOfResources()
        {
            var tuning = Text("used-tuning", "{ \"runSpeed\": 5 }");
            var abilities = Text("used-abilities", CustomAbilities);
            var input = Text("used-input", Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);

            _bootstrap.Use(ResourcePaths.NewFiles()
                .Set(ResourcePaths.TuningFile, tuning)
                .Set(ResourcePaths.AbilitiesFile, abilities)
                .Set(ResourcePaths.InputActionsFile, input));

            var serialized = new SerializedObject(_bootstrap);
            Assert.That(serialized.FindProperty("_abilities._asset").objectReferenceValue, Is.SameAs(abilities), "the slot is saved with the scene");
            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.SameAs(tuning));
            Assert.That(_bootstrap.Files[ResourcePaths.RoomsFile], Is.Null);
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

            _bootstrap.Use(ResourcePaths.NewFiles());

            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.Null);
            Assert.That(
                _bootstrap.ReadContent(new List<string>()).Spec.RunSpeed,
                Is.EqualTo(Bootstrap.LoadContentFromResources(new List<string>()).Spec.RunSpeed));
            Assert.Throws<System.ArgumentNullException>(() => _bootstrap.Use(null));
        }

        [Test]
        public void ASetMissingAKitFileNameIsRefusedWithoutChangingTheSlots()
        {
            var tuning = Text("kept-tuning", "{ \"runSpeed\": 5 }");
            Set("_tuning", tuning);
            var fewer = new DataFileSet(new[] { ResourcePaths.TuningFile, ResourcePaths.RoomsFile }).Set(ResourcePaths.TuningFile, Text("other", "{}"));

            Assert.Throws<System.ArgumentException>(() => _bootstrap.Use(fewer));
            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.SameAs(tuning));
        }

        [Test]
        public void FilesFromAResourcesFolderAreFoundByTheKitFileNames()
        {
            var files = ResourcePaths.FilesIn(ResourcePaths.Folder + "/");

            Assert.That(files[ResourcePaths.TuningFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.TuningPath)));
            Assert.That(files[ResourcePaths.AbilitiesFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.AbilitiesPath)));
            Assert.That(files[ResourcePaths.EnemiesFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.EnemiesPath)));
            Assert.That(files[ResourcePaths.BehaviorsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.BehaviorsPath)));
            Assert.That(files[ResourcePaths.RoomsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.RoomsPath)));
            Assert.That(files[ResourcePaths.InputActionsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath)));
            Assert.That(files[ResourcePaths.FeedbackFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.FeedbackPath)));
            Assert.That(files[ResourcePaths.SoundsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.SoundsPath)));

            var missing = ResourcePaths.FilesIn("PlatformerNoSuchFolder");
            Assert.That(missing.Names.Select(name => missing[name]), Has.All.Null);
            Assert.Throws<System.ArgumentException>(() => ResourcePaths.FilesIn(" "));
            Assert.Throws<System.ArgumentException>(() => ResourcePaths.FilesIn(null));
            Assert.That(ResourcePaths.FilesIn(ResourcePaths.Folder + "\\")[ResourcePaths.RoomsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.RoomsPath)));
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
                || look.Shot.IsSet || look.Attack.IsSet || look.Ghost.IsSet || look.Material.IsSet,
                Is.False);
            Assert.That(look.Entries, Is.Empty);

            Assert.That(_bootstrap.SoundCatalog, Is.Null);
            Assert.That(_bootstrap.MusicCatalog, Is.Null);
            Assert.That(_bootstrap.Files[ResourcePaths.SoundsFile], Is.Null);
            Assert.That(_bootstrap.Sounds, Is.Null, "the sound player is added in Awake");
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
        public void TheCatalogsSetOnTheBootstrapAreHandedToThePlayers()
        {
            WireCamera();
            var sounds = Catalog(SoundKeys.Saved);
            var music = ScriptableObject.CreateInstance<GameKit.Runtime.MusicCatalog>();
            _made.Add(music);
            SetReference("_soundCatalog", sounds);
            SetReference("_musicCatalog", music);

            Call("Awake");

            Assert.That(_bootstrap.SoundCatalog, Is.SameAs(sounds));
            Assert.That(_bootstrap.Sounds.Catalog, Is.SameAs(sounds));
            Assert.That(_bootstrap.MusicCatalog, Is.SameAs(music));
            Assert.That(_bootstrap.Music.Catalog, Is.SameAs(music));
        }

        [Test]
        public void WithNoSoundsSetTheKitSoundsAreRead()
        {
            var spec = _bootstrap.ReadSounds();

            Assert.That(spec.Sounds.Select(s => s.Key), Is.EquivalentTo(SoundKeys.All));
        }

        [Test]
        public void ASetSoundsFileIsReadInsteadOfTheKitFile()
        {
            Set("_sounds", Text("custom-sounds", "{ \"sounds\": [ { \"key\": \"won\", \"volume\": 0.5 } ] }"));

            var spec = _bootstrap.ReadSounds();

            Assert.That(spec.Sounds.Select(s => s.Key), Is.EqualTo(_wonOnly));
            Assert.That(spec.Find(SoundKeys.Won).Volume, Is.EqualTo(0.5f));
            Assert.That(_bootstrap.Files[ResourcePaths.SoundsFile].name, Is.EqualTo("custom-sounds"));
        }

        [Test]
        public void ASoundsFileThatCannotBeReadPlaysOnlyTheCatalogClips()
        {
            Set("_sounds", Text("broken-sounds", "{ not json"));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("broken-sounds.*playing the catalog clips"));

            var spec = _bootstrap.ReadSounds();

            Assert.That(spec.Sounds, Is.Empty);
        }

        [Test]
        public void AwakeGivesTheKitSoundsAndFeedbackToThePartsTheHostAdds()
        {
            WireCamera();

            Call("Awake");

            Assert.That(_bootstrap.Host, Is.Not.Null);
            Assert.That(_bootstrap.Host.gameObject, Is.SameAs(_bootstrap.gameObject));
            Assert.That(_bootstrap.Host.IsPrepared, Is.True);
            Assert.That(_bootstrap.Host.Options.KeyPrefix, Is.EqualTo(Bootstrap.SettingsKeyPrefix));
            Assert.That(_bootstrap.Host.Options.MapName, Is.EqualTo(InputActions.MapName));
            Assert.That(_bootstrap.Host.PauseAction, Is.SameAs(_bootstrap.Controls.Pause));
            Assert.That(_bootstrap.Sounds, Is.SameAs(_bootstrap.Host.Sounds));
            Assert.That(SoundKeys.All.Select(_bootstrap.Sounds.Spec.Find), Has.All.Not.Null);
            Assert.That(_bootstrap.Feedback.Sounds, Is.SameAs(_bootstrap.Sounds), "the feedback rows play their sound through the same player");
            Assert.That(_bootstrap.Music, Is.SameAs(_bootstrap.Host.Music));
            Assert.That(_bootstrap.Settings, Is.SameAs(_bootstrap.Host.PauseMenu));
            Assert.That(_bootstrap.Host.PauseScreen, Is.Not.Null, "the stand-in screen lets the volume be changed without a game screen");
        }

        [Test]
        public void AHostPlacedBeforeAwakeIsTheOneThatIsPrepared()
        {
            WireCamera();
            var placed = _bootstrap.gameObject.AddComponent<GameKit.Runtime.KitHost>();
            placed.HasTouchscreen = () => false;

            Call("Awake");

            Assert.That(_bootstrap.Host, Is.SameAs(placed));
            Assert.That(_bootstrap.GetComponents<GameKit.Runtime.KitHost>(), Has.Length.EqualTo(1));
            Assert.That(placed.TouchControls, Is.Null, "no touch controls without a touchscreen");
        }

        [Test]
        public void WithATouchscreenTheKitTouchControlsAreLaidOut()
        {
            WireCamera();
            var placed = _bootstrap.gameObject.AddComponent<GameKit.Runtime.KitHost>();
            placed.HasTouchscreen = () => true;
            var asset = Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath);
            var spec = GameKit.Core.TouchControlsJson.Parse(asset.text, asset.name);

            Call("Awake");

            var root = placed.TouchControls;
            Assert.That(root, Is.Not.Null);
            var ids = root.GetComponentsInChildren<GameKit.Runtime.OnScreenTouchControl>(true).Select(c => c.ControlId).ToArray();
            Assert.That(ids, Is.EquivalentTo(spec.Sticks.Select(s => s.Id).Concat(spec.Buttons.Select(b => b.Id))));
            Assert.That(ids, Is.Not.EquivalentTo(GameKit.Core.TouchControlsSpec.Default.Buttons.Select(b => b.Id).Concat(GameKit.Core.TouchControlsSpec.Default.Sticks.Select(s => s.Id))), "the kit layout, not the core default");
        }

        [TestCase("OnPlayerAttacked", SoundKeys.Attack)]
        [TestCase("OnPlayerHurt", SoundKeys.PlayerHurt)]
        [TestCase("OnEnemyHurt", SoundKeys.EnemyHit)]
        [TestCase("OnEnemyKilled", SoundKeys.EnemyDown)]
        [TestCase("OnEnemyShot", SoundKeys.EnemyShot)]
        [TestCase("OnAbilityGained", SoundKeys.AbilityGained)]
        [TestCase("OnSaved", SoundKeys.Saved)]
        [TestCase("OnRoomEntered", SoundKeys.RoomEntered)]
        [TestCase("OnEnded", SoundKeys.Lost)]
        public void EachEventPlaysItsSoundKey(string handler, string key)
        {
            WireCamera();
            SetReference("_soundCatalog", Catalog(SoundKeys.All.ToArray()));
            Call("Awake");
            Call("Start");

            Raise(handler);

            var play = _bootstrap.Sounds.LastPlay;
            Assert.That(play.Key, Is.EqualTo(key));
            Assert.That(play.Outcome, Is.EqualTo(GameKit.Core.SoundOutcome.Played));
            Assert.That(play.ClipId, Is.EqualTo(key), "the catalog clip is found by the key");
        }

        [Test]
        public void WithoutAnyClipEveryEventIsPlayedWithoutAWarning()
        {
            WireCamera();
            SetReference("_soundCatalog", Catalog());
            Call("Awake");
            Call("Start");
            var warnings = new List<string>();
            void Listen(string message, string stack, LogType type)
            {
                var aboutSound = message.StartsWith(GameKit.Runtime.SoundPlayer.LogTag, StringComparison.Ordinal)
                    || message.StartsWith(GameKit.Runtime.FeedbackPlayer.LogTag, StringComparison.Ordinal)
                    || message.StartsWith(Log.Tag, StringComparison.Ordinal);
                if (type != LogType.Log && aboutSound)
                {
                    warnings.Add(message);
                }
            }

            Application.logMessageReceived += Listen;
            try
            {
                foreach (var handler in new[] { "OnPlayerAttacked", "OnPlayerHurt", "OnEnemyHurt", "OnEnemyKilled", "OnEnemyShot", "OnAbilityGained", "OnSaved", "OnRoomEntered", "OnEnded" })
                {
                    Raise(handler);
                    Assert.That(_bootstrap.Sounds.LastPlay.Outcome, Is.EqualTo(GameKit.Core.SoundOutcome.NoClip), handler);
                }
            }
            finally
            {
                Application.logMessageReceived -= Listen;
            }

            Assert.That(warnings, Is.Empty);
        }

        [Test]
        public void TheMusicFollowsPlayingLosingAndPlayingAgain()
        {
            WireCamera();
            Call("Awake");
            Assert.That(_bootstrap.Music.Cue, Is.EqualTo(GameKit.Core.MusicCue.None));

            Call("Start");
            Assert.That(_bootstrap.Music.Cue, Is.EqualTo(GameKit.Core.MusicCue.Match));

            Raise("OnEnded", Outcome.Lost);
            Assert.That(_bootstrap.Music.Cue, Is.EqualTo(GameKit.Core.MusicCue.Defeat));

            _bootstrap.Restart();
            Assert.That(_bootstrap.Music.Cue, Is.EqualTo(GameKit.Core.MusicCue.Match));
        }

        [Test]
        public void AnEmptyMusicCatalogKeepsTheGameGoingSilently()
        {
            WireCamera();
            var music = ScriptableObject.CreateInstance<GameKit.Runtime.MusicCatalog>();
            _made.Add(music);
            SetReference("_musicCatalog", music);
            Call("Awake");

            Call("Start");
            Raise("OnEnded", Outcome.Lost);

            Assert.That(_bootstrap.Music.Cue, Is.EqualTo(GameKit.Core.MusicCue.Defeat));
            Assert.That(_bootstrap.Music.TargetClip, Is.Null);
            Assert.That(_bootstrap.IsReady, Is.True);
        }

        [Test]
        public void NothingIsPlayedBeforeAwake()
        {
            Assert.That(_bootstrap.IsReady, Is.False);
            Assert.That(_bootstrap.Game, Is.Null);
            Assert.That(_bootstrap.Stage, Is.Null);
            Assert.Throws<System.InvalidOperationException>(() => _bootstrap.NewGame());
        }

        [Test]
        public void TheFirstGameStartsInStartSoAReceiverAddedAfterAwakeHearsIt()
        {
            WireCamera();
            var started = new List<Game>();

            Call("Awake");
            Assert.That(_bootstrap.Game, Is.Null);
            _bootstrap.GameStarted += started.Add;
            Call("Start");

            Assert.That(_bootstrap.IsReady, Is.True);
            Assert.That(started, Is.EqualTo(new[] { _bootstrap.Game }));
        }

        [Test]
        public void AHealthReceiverReattachedOnContinuedKeepsHearingAfterARestart()
        {
            WireCamera();
            var changes = 0;
            void Attach(GameKit.Core.Health health) => health.Changed += () => changes++;
            _bootstrap.GameStarted += game =>
            {
                Attach(game.Health);
                game.Continued += () => Attach(game.Health);
            };
            Call("Awake");
            Call("Start");
            var before = _bootstrap.Game.Health;

            _bootstrap.Restart();

            Assert.That(_bootstrap.Game.Health, Is.Not.SameAs(before));
            _bootstrap.Game.Health.TakeDamage(1);
            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void TheSaveSlotIsTheKitDefaultUntilAGameNamesItsOwn()
        {
            Assert.That(_bootstrap.SaveSlot, Is.EqualTo(Game.DefaultSaveSlot));

            _bootstrap.UseSaveSlot(" other-game ");

            Assert.That(_bootstrap.SaveSlot, Is.EqualTo("other-game"));
            Assert.That(new SerializedObject(_bootstrap).FindProperty("_saveSlot").stringValue, Is.EqualTo("other-game"), "the slot is saved with the scene");
            Assert.Throws<ArgumentException>(() => _bootstrap.UseSaveSlot(null));
            Assert.Throws<ArgumentException>(() => _bootstrap.UseSaveSlot(" "));
            Assert.Throws<ArgumentNullException>(() => _bootstrap.UseSaves(null));
            Assert.That(_bootstrap.SaveSlot, Is.EqualTo("other-game"));
        }

        [Test]
        public void ASaveLeftByAnEarlierRunIsWhereALossReturnsTo()
        {
            WireCamera();
            _bootstrap.UseSaveSlot("other-game");
            _saves.Slots["other-game"] = ProgressJson.Write(new Progress("pit", "pit-save", new[] { "dash" }, new[] { "dash-orb" }));
            Call("Awake");
            Call("Start");
            Assert.That(_bootstrap.Game.Room.Id, Is.EqualTo("entry"), "a new game starts at the beginning");

            _bootstrap.Restart();

            Assert.That(_bootstrap.Game.Room.Id, Is.EqualTo("pit"));
            Assert.That(_bootstrap.Game.LastSave.SavePoint, Is.EqualTo("pit-save"));
        }

        [Test]
        public void ASaveInAnotherSlotIsNotRead()
        {
            WireCamera();
            _saves.Slots[Game.DefaultSaveSlot] = ProgressJson.Write(new Progress("pit", "pit-save", new[] { "dash" }, new[] { "dash-orb" }));
            _bootstrap.UseSaveSlot("other-game");
            Call("Awake");
            Call("Start");

            _bootstrap.Restart();

            Assert.That(_bootstrap.Game.Room.Id, Is.EqualTo("entry"));
            Assert.That(_bootstrap.Game.LastSave, Is.Null);
        }

        [Test]
        public void WithNoFeedbackSetTheKitFeedbackIsRead()
        {
            var spec = _bootstrap.ReadFeedback();

            Assert.That(FeedbackKeys.All.Select(spec.Find), Has.All.Not.Null);
        }

        [Test]
        public void ASetFeedbackIsReadInsteadOfTheKitFile()
        {
            Set("_feedback", Text("custom-feedback", "{ \"feedbacks\": [ { \"key\": \"won\", \"hitStop\": \"heavy\" } ] }"));

            var spec = _bootstrap.ReadFeedback();

            Assert.That(spec.Feedbacks.Select(f => f.Key), Is.EqualTo(_wonOnly));
            Assert.That(spec.Find(FeedbackKeys.Won).HitStop, Is.EqualTo("heavy"));
            Assert.That(_bootstrap.Files[ResourcePaths.FeedbackFile].name, Is.EqualTo("custom-feedback"));
        }

        [Test]
        public void AFeedbackThatCannotBeReadPlaysNothing()
        {
            Set("_feedback", Text("broken-feedback", "{ not json"));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("broken-feedback.*no feedback is played"));

            var spec = _bootstrap.ReadFeedback();

            Assert.That(spec.Feedbacks, Is.Empty);
        }

        [Test]
        public void AwakeWiresTheFeedbackAndThePauseToTheKitControls()
        {
            WireCamera();

            Call("Awake");

            Assert.That(_bootstrap.Feedback, Is.Not.Null);
            Assert.That(_bootstrap.Feedback.gameObject, Is.SameAs(_bootstrap.gameObject));
            Assert.That(FeedbackKeys.All.Select(_bootstrap.Feedback.Spec.Find), Has.All.Not.Null);
            var settings = _bootstrap.Settings;
            Assert.That(settings, Is.Not.Null);
            Assert.That(settings.IsConfigured, Is.True);
            Assert.That(settings.Keys.Prefix, Is.EqualTo(Bootstrap.SettingsKeyPrefix));
            Assert.That(settings.Actions, Is.SameAs(_bootstrap.Controls.Actions));
            Assert.That(settings.Spec.SuspendMaps, Is.EqualTo(_kitMap));
            Assert.That(settings.Spec.KeepEnabled, Has.Member(InputActions.PausePath));
            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(_bootstrap.ContentHash, Is.EqualTo(Bootstrap.ContentHashOf(_bootstrap.Files)));
        }

        [Test]
        public void ThePauseOpensAndClosesWithoutAnyScreen()
        {
            WireCamera();
            Call("Awake");
            Call("Start");
            var opened = 0;
            var closed = 0;
            _bootstrap.Settings.Opened += () => opened++;
            _bootstrap.Settings.Closed += () => closed++;

            Assert.That(_bootstrap.TogglePause(), Is.True);
            Assert.That(_bootstrap.IsPaused, Is.True);
            Assert.That(_bootstrap.Settings.Menu.IsOpen, Is.True);
            Assert.That(_bootstrap.TogglePause(), Is.True);

            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(opened, Is.EqualTo(1));
            Assert.That(closed, Is.EqualTo(1));
        }

        [Test]
        public void ARestartLeavesNoPauseBehind()
        {
            WireCamera();
            Call("Awake");
            Call("Start");
            var timeScale = Time.timeScale;
            Assert.That(_bootstrap.OpenPause(), Is.True);

            _bootstrap.NewGame();

            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(timeScale));
        }

        [Test]
        public void ARestartLeavesNoHitStopBehind()
        {
            WireCamera();
            Call("Awake");
            Call("Start");

            Assert.That(_bootstrap.Feedback.Play(FeedbackKeys.Lost), Is.True);
            Assert.That(_bootstrap.Feedback.HitStopRemainingSeconds, Is.GreaterThan(0f));

            _bootstrap.Restart();

            Assert.That(_bootstrap.Feedback.HitStopRemainingSeconds, Is.Zero);
            Assert.That(_bootstrap.Feedback.ActivePulses, Is.Zero);
        }

        [Test]
        public void TheContentHashFollowsTheGameplayFilesOnly()
        {
            var kit = Bootstrap.ContentHashOf(ResourcePaths.NewFiles());

            Assert.That(Bootstrap.ContentHashOf(_bootstrap.Files), Is.EqualTo(kit));
            Assert.That(
                Bootstrap.ContentHashOf(ResourcePaths.NewFiles().Set(ResourcePaths.FeedbackFile, Text("other-feedback", "{ }"))),
                Is.EqualTo(kit),
                "the feel does not change how a run plays");
            Assert.That(
                Bootstrap.ContentHashOf(ResourcePaths.NewFiles().Set(ResourcePaths.SoundsFile, Text("other-sounds", "{ }"))),
                Is.EqualTo(kit),
                "the sounds do not change how a run plays, so a kept ghost still runs");
            Assert.That(
                Bootstrap.ContentHashOf(ResourcePaths.NewFiles().Set(ResourcePaths.TuningFile, Text("other-tuning", "{ \"runSpeed\": 5 }"))),
                Is.Not.EqualTo(kit));
        }

        private void WireCamera()
        {
            var camera = new GameObject("TestCamera").AddComponent<Camera>();
            _made.Add(camera.gameObject);
            _bootstrap.Wire(camera);
        }

        // Edit Mode では Awake と Start が走らないので、Play と同じ順に呼ぶ。
        private void Call(string message)
        {
            typeof(Bootstrap)
                .GetMethod(message, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(_bootstrap, null);
        }

        // Edit Mode では OnDestroy が走らないので、KitHost がつないだ時間・ポーズ・設定の購読をここで外し、ほかのテストへ持ち込まない。
        internal static void ReleaseHost(GameKit.Runtime.KitHost host)
        {
            if (host == null)
            {
                return;
            }

            typeof(GameKit.Runtime.KitHost)
                .GetMethod("OnDestroy", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(host, null);
        }

        // Game のイベントは外から出せないので、Bootstrap が付けた受け手を直に呼ぶ。引数を渡さなければ、負けと空の値で呼ぶ。
        private void Raise(string handler, params object[] args)
        {
            var method = typeof(Bootstrap).GetMethod(handler, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, handler);
            if (args.Length == 0)
            {
                args = method.GetParameters()
                    .Select(p => p.ParameterType == typeof(Outcome) ? Outcome.Lost : p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null)
                    .ToArray();
            }

            method.Invoke(_bootstrap, args);
        }

        private GameKit.Runtime.SoundCatalog Catalog(params string[] ids)
        {
            var catalog = ScriptableObject.CreateInstance<GameKit.Runtime.SoundCatalog>();
            _made.Add(catalog);
            var entries = new List<GameKit.Runtime.LookEntry<AudioClip>>();
            foreach (var id in ids)
            {
                var clip = AudioClip.Create(id, 441, 1, 44100, false);
                _made.Add(clip);
                entries.Add(new GameKit.Runtime.LookEntry<AudioClip>(id, clip));
            }

            catalog.Clips = entries;
            return catalog;
        }

        private TextAsset Text(string name, string text)
        {
            var asset = new TextAsset(text) { name = name };
            _made.Add(asset);
            return asset;
        }

        private void Set(string field, Object asset)
        {
            SetReference(field + "._asset", asset);
        }

        private void SetReference(string path, Object asset)
        {
            var serialized = new SerializedObject(_bootstrap);
            var property = serialized.FindProperty(path);
            Assert.That(property, Is.Not.Null, path);
            property.objectReferenceValue = asset;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private sealed class SlotStorage : GameKit.Core.ISaveStorage
        {
            public Dictionary<string, string> Slots { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

            public bool TryRead(string slot, out string text)
            {
                return Slots.TryGetValue(slot, out text);
            }

            public void Write(string slot, string text)
            {
                Slots[slot] = text;
            }

            public void Delete(string slot)
            {
                Slots.Remove(slot);
            }
        }
    }
}

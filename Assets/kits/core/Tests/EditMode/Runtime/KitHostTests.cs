using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // ゲームの Input Actions・本物の設定・プロジェクトの Resources に頼らないよう、アクションマップをテストの中で組み、テスト用の頭の文字列で保存し、Resources は何も無いものとして読む。
    public sealed class KitHostTests
    {
        private const string MapName = "Hero";
        private const string Prefix = "GameKit.Tests.KitHost";

        private const string TouchJson = "{\"sticks\": [{\"id\": \"walk\", \"action\": \"Walk\", \"x\": 0.2, \"y\": 0.3}],"
            + " \"buttons\": [{\"id\": \"fire\", \"action\": \"Fire\", \"x\": 0.8, \"y\": 0.25}, {\"id\": \"use\", \"action\": \"Use\", \"x\": 0.9, \"y\": 0.4}]}";

        private const string SceneJson = "{\"scenes\": [{\"id\": \"title\", \"scenePath\": \"Assets/Scenes/Title.unity\"}]}";

        private static readonly TelemetryOrigin _origin = new TelemetryOrigin("client", "session-1", "1.0.0", "Test");

        private readonly List<Object> _objects = new List<Object>();
        private readonly List<KitHost> _hosts = new List<KitHost>();

        private float _timeScaleBefore;
        private float _fixedDeltaTimeBefore;
        private IPauseState _pauseBefore;
        private VolumeSettings _volumeBefore;
        private AppliedControlSettingsOptions _controlOptionsBefore;
        private ControlSettings _controlsBefore;
        private InputActionAsset _asset;
        private InputAction _pause;

        [SetUp]
        public void SetUp()
        {
            _timeScaleBefore = Time.timeScale;
            _fixedDeltaTimeBefore = Time.fixedDeltaTime;
            _pauseBefore = TimeScaleArbiter.Pause;
            _volumeBefore = AppliedVolumeSettings.Current;
            _controlOptionsBefore = AppliedControlSettings.Options;
            _controlsBefore = AppliedControlSettings.Current;
            TimeScaleArbiter.ResetState();
            DeleteSaved();

            _asset = ScriptableObject.CreateInstance<InputActionAsset>();
            _asset.name = "KitHostTestActions";
            _asset.AddControlScheme(PlayerBindings.KeyboardMouseGroup);
            _asset.AddControlScheme(PlayerBindings.GamepadGroup);
            var hero = _asset.AddActionMap(MapName);
            var fire = hero.AddAction("Fire", InputActionType.Button);
            fire.AddBinding("<Keyboard>/f", groups: PlayerBindings.KeyboardMouseGroup);
            fire.AddBinding("<Gamepad>/buttonSouth", groups: PlayerBindings.GamepadGroup);
            var walk = hero.AddAction("Walk", InputActionType.Value);
            walk.AddBinding("<Gamepad>/leftStick", groups: PlayerBindings.GamepadGroup);
            var use = hero.AddAction("Use", InputActionType.Button);
            use.AddBinding("<Gamepad>/buttonWest", groups: PlayerBindings.GamepadGroup);
            _pause = hero.AddAction("Pause", InputActionType.Button);
            _pause.AddBinding("<Keyboard>/escape", groups: PlayerBindings.KeyboardMouseGroup);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var host in _hosts)
            {
                if (host != null)
                {
                    host.Release();
                }
            }

            foreach (var runner in Object.FindObjectsByType<SceneTransitionRunner>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(runner.gameObject);
            }

            for (var i = _objects.Count - 1; i >= 0; i--)
            {
                if (_objects[i] != null)
                {
                    Object.DestroyImmediate(_objects[i]);
                }
            }

            _objects.Clear();
            _hosts.Clear();
            Object.DestroyImmediate(_asset);
            DeleteSaved();
            TimeScaleArbiter.ResetState();
            TimeScaleArbiter.Pause = _pauseBefore;
            Time.timeScale = _timeScaleBefore;
            Time.fixedDeltaTime = _fixedDeltaTimeBefore;
            AppliedVolumeSettings.Apply(_volumeBefore);
            AppliedControlSettings.Configure(_controlOptionsBefore);
            AppliedControlSettings.Apply(_controlsBefore);
        }

        [Test]
        public void PreparingAddsEachPartAndWiresThemTogether()
        {
            var host = Create();

            host.Prepare(Options());

            Assert.That(host.IsPrepared, Is.True);
            Assert.That(host.Sounds, Is.SameAs(host.GetComponent<SoundPlayer>()));
            Assert.That(host.ScreenEffects, Is.SameAs(host.GetComponent<ScreenEffects>()));
            Assert.That(host.Feedback, Is.SameAs(host.GetComponent<FeedbackPlayer>()));
            Assert.That(host.Feedback.Sounds, Is.SameAs(host.Sounds));
            Assert.That(host.Feedback.ScreenEffects, Is.SameAs(host.ScreenEffects));
            Assert.That(host.Music, Is.SameAs(host.GetComponent<MusicPlayback>()));
            Assert.That(host.SpeechDucker.Playback, Is.SameAs(host.Music));
            Assert.That(host.PauseMenu, Is.SameAs(host.GetComponent<SettingsMenuHost>()));
            Assert.That(host.PauseMenu.IsConfigured, Is.True);
            Assert.That(host.PauseMenu.Keys.Prefix, Is.EqualTo(Prefix));
            Assert.That(host.PauseMenu.Actions, Is.SameAs(_asset));
            Assert.That(host.AutoPauser, Is.SameAs(host.GetComponent<AutoPauser>()));
            Assert.That(host.AutoPauser.State, Is.SameAs(host.PauseMenu.State), "focus loss opens the settings menu");
            Assert.That(host.PauseScreen, Is.SameAs(host.GetComponent<SettingsMenuScreen>()));
            Assert.That(host.ButtonGlyphs, Is.Not.Null);
            Assert.That(TimeScaleArbiter.Pause, Is.SameAs(host.PauseMenu));
            Assert.That(TimeScaleArbiter.Rule, Is.EqualTo(SlowMotion.On));
        }

        [Test]
        public void ThePauseActionIsFoundInTheMapAndKeptEnabledWhilePaused()
        {
            var host = Create();

            host.Prepare(Options());

            Assert.That(host.PauseAction, Is.SameAs(_pause));
            Assert.That(host.PauseMenu.Spec.KeepEnabled, Has.Member(MapName + "/Pause"));
        }

        [Test]
        public void PlacedPartsAreUsedAndNeverDoubled()
        {
            var host = Create();
            var sounds = host.gameObject.AddComponent<SoundPlayer>();
            var feedback = host.gameObject.AddComponent<FeedbackPlayer>();
            var elsewhere = NewObject("KitHostTests.Placed");
            var music = elsewhere.AddComponent<MusicPlayback>();
            var menu = elsewhere.AddComponent<SettingsMenuHost>();

            host.Prepare(Options());

            Assert.That(host.Sounds, Is.SameAs(sounds));
            Assert.That(host.Feedback, Is.SameAs(feedback));
            Assert.That(host.Music, Is.SameAs(music));
            Assert.That(host.PauseMenu, Is.SameAs(menu));
            Assert.That(feedback.Sounds, Is.SameAs(sounds));
            Assert.That(Object.FindObjectsByType<SoundPlayer>(FindObjectsSortMode.None), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsByType<FeedbackPlayer>(FindObjectsSortMode.None), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsByType<MusicPlayback>(FindObjectsSortMode.None), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsByType<SettingsMenuHost>(FindObjectsSortMode.None), Has.Length.EqualTo(1));
            Assert.That(host.GetComponent<MusicPlayback>(), Is.Null);
            Assert.That(host.PauseScreen.gameObject, Is.SameAs(elsewhere), "the screen shows the menu on its own object");
        }

        [Test]
        public void APlacedFeedbackPlayerKeepsTheSoundPlayerItWasGiven()
        {
            var host = Create();
            var other = NewObject("KitHostTests.OtherSounds").AddComponent<SoundPlayer>();
            var feedback = host.gameObject.AddComponent<FeedbackPlayer>();
            feedback.Sounds = other;

            host.Prepare(Options());

            Assert.That(feedback.Sounds, Is.SameAs(other));
        }

        [Test]
        public void PartsLeftOutAreNotCreated()
        {
            var host = Create();
            const KitHostParts leftOut = KitHostParts.Sounds | KitHostParts.Feedback | KitHostParts.HitStop | KitHostParts.Music | KitHostParts.SpeechDucking
                | KitHostParts.PauseMenu | KitHostParts.AutoPause | KitHostParts.PauseScreen | KitHostParts.TouchControls | KitHostParts.SceneTransitions;
            host.HasTouchscreen = () => true;
            host.ResourceReader = path => path == SceneTransitionJson.ResourcePath ? Text(SceneJson) : null;

            host.Prepare(Options().Without(leftOut));

            Assert.That(host.Sounds, Is.Null);
            Assert.That(host.Feedback, Is.Null);
            Assert.That(host.Music, Is.Null);
            Assert.That(host.SpeechDucker, Is.Null);
            Assert.That(host.PauseMenu, Is.Null);
            Assert.That(host.AutoPauser, Is.Null);
            Assert.That(host.PauseScreen, Is.Null);
            Assert.That(host.TouchControls, Is.Null);
            Assert.That(host.SceneTransitions, Is.Null);
            Assert.That(host.GetComponent<SoundPlayer>(), Is.Null);
            Assert.That(host.GetComponent<FeedbackPlayer>(), Is.Null);
            Assert.That(host.GetComponent<MusicPlayback>(), Is.Null);
            Assert.That(host.GetComponent<MusicSpeechDucker>(), Is.Null);
            Assert.That(host.GetComponent<SettingsMenuHost>(), Is.Null);
            Assert.That(host.GetComponent<AutoPauser>(), Is.Null);
            Assert.That(host.GetComponent<SettingsMenuScreen>(), Is.Null);
            Assert.That(Object.FindAnyObjectByType<OnScreenTouchControl>(), Is.Null);
            Assert.That(Object.FindAnyObjectByType<SceneTransitionRunner>(), Is.Null);
            Assert.That(host.ScreenEffects, Is.Not.Null, "the parts not left out are still there");
            Assert.That(TimeScaleArbiter.Rule, Is.EqualTo(SlowMotion.Off), "a rhythm game keeps hit stops from slowing time");
            Assert.That(TimeScaleArbiter.Pause, Is.Null);
        }

        [Test]
        public void APlacedPartLeftOutIsNotWired()
        {
            var host = Create();
            var sounds = host.gameObject.AddComponent<SoundPlayer>();

            host.Prepare(Options().Without(KitHostParts.Sounds));

            Assert.That(host.Sounds, Is.Null);
            Assert.That(host.Feedback.Sounds, Is.Null);
            Assert.That(host.GetComponent<SoundPlayer>(), Is.SameAs(sounds), "the placed part is left where it was");
        }

        [Test]
        public void WithoutATelemetryRecorderNoCrashCaptureIsAttached()
        {
            var host = Create();

            host.Prepare(Options());

            Assert.That(host.CrashCapture, Is.Null);
        }

        [Test]
        public void AGivenTelemetryRecorderIsWiredToTheCrashCaptureUntilReleased()
        {
            var host = Create();
            using var recorder = NewRecorder();

            host.Prepare(new KitHostOptions(Prefix, _asset, MapName, telemetry: recorder));

            Assert.That(host.CrashCapture, Is.Not.Null);
            Assert.That(host.CrashCapture.IsAttached, Is.True);

            host.Release();

            Assert.That(host.CrashCapture.IsAttached, Is.False);
        }

        [Test]
        public void PreparingTwiceIsRefused()
        {
            var host = Create();
            host.Prepare(Options());

            Assert.Throws<InvalidOperationException>(() => host.Prepare(Options()));
        }

        [Test]
        public void TheOptionsRefuseABlankPrefixAndUnknownParts()
        {
            Assert.Throws<ArgumentException>(() => new KitHostOptions(" "));
            Assert.Throws<ArgumentException>(() => new KitHostOptions(Prefix, mapName: " "));
            Assert.Throws<ArgumentOutOfRangeException>(() => new KitHostOptions(Prefix, parts: (KitHostParts)(1 << 20)));
        }

        [Test]
        public void SettlingClosesThePauseAndPutsTheTimeBack()
        {
            var host = Create();
            host.Prepare(Options());
            Time.timeScale = 1f;
            Assert.That(host.PauseMenu.Open(), Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(PauseState.FrozenTimeScale));

            host.Settle();

            Assert.That(host.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [Test]
        public void SettlingDropsTheHitStopAndPutsTheSpeedBackAtOnce()
        {
            var host = Create();
            host.Prepare(Options());
            Time.timeScale = 1f;
            var reason = host.Feedback.HitStopSpec.Reason;
            Assert.That(TimeScaleArbiter.Request(reason, 0.1f, 5f), Is.EqualTo(TimeScaleRefusal.None));
            TimeScaleArbiter.Tick(0.01f, false);
            Assert.That(Time.timeScale, Is.EqualTo(0.1f).Within(1e-5f));

            host.Settle();

            Assert.That(TimeScaleArbiter.Requests, Is.Empty);
            Assert.That(Time.timeScale, Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void SettlingPutsTheMusicBackUp()
        {
            var host = Create();
            host.Prepare(Options());
            host.Music.Duck("cutscene");
            Assert.That(host.Music.IsDucking("cutscene"), Is.True);

            host.Settle();

            Assert.That(host.Music.DuckReasonCount, Is.Zero);
        }

        [Test]
        public void ReleasingTakesThePauseBackFromTheTimeScaleArbiter()
        {
            var host = Create();
            host.Prepare(Options());
            host.PauseMenu.Open();

            host.Release();

            Assert.That(TimeScaleArbiter.Pause, Is.Null);
            Assert.That(host.PauseMenu.IsOpen, Is.False);
        }

        [Test]
        public void TouchControlsFollowTheKitJsonOnlyWithATouchscreen()
        {
            var host = Create();
            host.HasTouchscreen = () => true;
            host.ResourceReader = path => path == TouchControlsJson.ResourcePath ? Text(TouchJson) : null;

            host.Prepare(Options());

            Assert.That(host.TouchControls, Is.Not.Null);
            Assert.That(host.TouchControls.transform.parent, Is.SameAs(host.transform));
            Assert.That(host.TouchControls.activeSelf, Is.True);
            var sticks = host.TouchControls.GetComponentsInChildren<TouchStick>(true);
            var buttons = host.TouchControls.GetComponentsInChildren<TouchButton>(true);
            Assert.That(sticks, Has.Length.EqualTo(1));
            Assert.That(sticks[0].ControlId, Is.EqualTo("walk"));
            Assert.That(sticks[0].Actions, Is.SameAs(_asset));
            Assert.That(buttons, Has.Length.EqualTo(2));
            Assert.That(buttons[0].ControlId, Is.EqualTo("fire"));
            Assert.That(buttons[1].ControlId, Is.EqualTo("use"));
        }

        [Test]
        public void WithoutTheKitJsonTouchControlsUseTheDefaultLayout()
        {
            var host = Create();
            host.HasTouchscreen = () => true;

            host.Prepare(Options());

            var sticks = host.TouchControls.GetComponentsInChildren<TouchStick>(true);
            var buttons = host.TouchControls.GetComponentsInChildren<TouchButton>(true);
            Assert.That(sticks, Has.Length.EqualTo(TouchControlsSpec.Default.Sticks.Count));
            Assert.That(sticks[0].ControlId, Is.EqualTo(TouchControlsSpec.DefaultStickId));
            Assert.That(buttons, Has.Length.EqualTo(TouchControlsSpec.Default.Buttons.Count));
            Assert.That(buttons[0].ControlId, Is.EqualTo(TouchControlsSpec.DefaultButtonId));
        }

        [Test]
        public void WithoutATouchscreenNoTouchControlsAreMade()
        {
            var host = Create();
            host.HasTouchscreen = () => false;

            host.Prepare(Options());

            Assert.That(host.TouchControls, Is.Null);
            Assert.That(Object.FindAnyObjectByType<OnScreenTouchControl>(), Is.Null);
        }

        [Test]
        public void PlacedTouchControlsAreUsedInsteadOfMakingMore()
        {
            var host = Create();
            host.HasTouchscreen = () => true;
            var placed = NewObject("KitHostTests.PlacedTouch");
            placed.SetActive(false);
            placed.AddComponent<TouchButton>();

            host.Prepare(Options());

            Assert.That(host.TouchControls, Is.Null);
            Assert.That(Object.FindObjectsByType<TouchButton>(FindObjectsInactive.Include, FindObjectsSortMode.None), Has.Length.EqualTo(1));
        }

        [Test]
        public void ASceneTableMakesOneRootSceneTransitionRunner()
        {
            var host = Create();
            host.ResourceReader = path => path == SceneTransitionJson.ResourcePath ? Text(SceneJson) : null;

            host.Prepare(Options());

            Assert.That(host.SceneTransitions, Is.Not.Null);
            Assert.That(host.SceneTransitions.transform.parent, Is.Null);
            Assert.That(host.SceneTransitions.Spec.Find("title"), Is.Not.Null);
            Assert.That(Object.FindObjectsByType<SceneTransitionRunner>(FindObjectsSortMode.None), Has.Length.EqualTo(1));
        }

        [Test]
        public void WithoutASceneTableNoSceneTransitionRunnerIsMade()
        {
            var host = Create();

            host.Prepare(Options());

            Assert.That(host.SceneTransitions, Is.Null);
            Assert.That(Object.FindAnyObjectByType<SceneTransitionRunner>(), Is.Null);
        }

        [Test]
        public void APlacedSceneTransitionRunnerIsUsed()
        {
            var host = Create();
            host.ResourceReader = path => path == SceneTransitionJson.ResourcePath ? Text(SceneJson) : null;
            var placed = NewObject("KitHostTests.PlacedRunner").AddComponent<SceneTransitionRunner>();

            host.Prepare(Options());

            Assert.That(host.SceneTransitions, Is.SameAs(placed));
            Assert.That(Object.FindObjectsByType<SceneTransitionRunner>(FindObjectsSortMode.None), Has.Length.EqualTo(1));
        }

        [Test]
        public void SavedAccessibilityReachesTheScreenEffectsTheMessageWindowAndTheGame()
        {
            var window = NewObject("KitHostTests.Window").AddComponent<MessageWindow>();
            var host = Create();
            var applied = new List<ControlSettings>();
            host.AccessibilityApplied += applied.Add;
            host.Prepare(Options());
            var larger = AccessibilitySettings.Default.With(AccessibilityValue.TextScale, AccessibilitySettings.RangeOf(AccessibilityValue.TextScale).Max);

            AppliedControlSettings.Apply(AppliedControlSettings.Current.WithAccessibility(larger));

            Assert.That(host.ScreenEffects.Accessibility, Is.EqualTo(larger));
            Assert.That(window.Accessibility, Is.EqualTo(larger));
            Assert.That(host.Accessibility, Is.EqualTo(larger));
            Assert.That(applied, Is.Not.Empty);
            Assert.That(applied[applied.Count - 1].Accessibility, Is.EqualTo(larger));
            var view = (StandInMessageWindowView)window.View;
            Assert.That(view.TextScale, Is.EqualTo(larger.TextScale));
        }

        [Test]
        public void AfterReleasingAccessibilityIsNoLongerPassedOn()
        {
            var host = Create();
            host.Prepare(Options());
            var before = host.ScreenEffects.Accessibility;
            host.Release();
            var larger = AccessibilitySettings.Default.With(AccessibilityValue.TextScale, AccessibilitySettings.RangeOf(AccessibilityValue.TextScale).Max);

            AppliedControlSettings.Apply(AppliedControlSettings.Current.WithAccessibility(larger));

            Assert.That(host.ScreenEffects.Accessibility, Is.EqualTo(before));
        }

        [Test]
        public void AMessageWindowMadeLaterTakesTheSettingWhenItsViewIsMade()
        {
            var window = NewObject("KitHostTests.LateWindow").AddComponent<MessageWindow>();
            var larger = AccessibilitySettings.Default.With(AccessibilityValue.TextScale, AccessibilitySettings.RangeOf(AccessibilityValue.TextScale).Max);

            window.Accessibility = larger;

            Assert.That(((StandInMessageWindowView)window.View).TextScale, Is.EqualTo(larger.TextScale));
        }

        [Test]
        public void GlyphsAreNotFoundBeforePreparingOrForABlankAction()
        {
            var host = Create();

            Assert.That(host.GlyphOf("Fire").IsFound, Is.False);

            host.Prepare(Options());

            Assert.That(host.GlyphOf(" ").IsFound, Is.False);
            Assert.That(host.GlyphSpriteOf(" "), Is.Null);
        }

        private static TelemetryRecorder NewRecorder()
        {
            return new TelemetryRecorder(
                TelemetrySpec.Default,
                _origin,
                false,
                () => throw new InvalidOperationException("no sink is made without consent"),
                () => new DateTime(2027, 1, 2, 0, 0, 0, DateTimeKind.Utc),
                () => 0.0,
                _ => { });
        }

        private static void DeleteSaved()
        {
            var keys = new SettingsMenuKeys(Prefix);
            PlayerPrefs.DeleteKey(keys.Volume);
            PlayerPrefs.DeleteKey(keys.Controls);
            PlayerPrefs.DeleteKey(keys.Bindings);
            PlayerPrefs.Save();
        }

        private KitHostOptions Options()
        {
            return new KitHostOptions(Prefix, _asset, MapName);
        }

        private KitHost Create()
        {
            var host = NewObject("KitHostTests").AddComponent<KitHost>();
            host.HasTouchscreen = () => false;
            host.ResourceReader = _ => null;
            _hosts.Add(host);
            return host;
        }

        private GameObject NewObject(string name)
        {
            var go = new GameObject(name);
            _objects.Add(go);
            return go;
        }

        private TextAsset Text(string json)
        {
            var text = new TextAsset(json);
            _objects.Add(text);
            return text;
        }
    }
}

using System.Linq;
using System.Reflection;
using Adv.Runtime;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Adv.Tests
{
    // EditMode では Awake が走らないので、Play と同じく Awake を呼び、キットの JSON で KitHost が用意されるかを見る。
    // タッチ操作を出すかは機器で決まるので、テストでは Touchscreen があるものとして KitHost を先に置く。
    public sealed class BootstrapHostTests
    {
        private float _timeScaleBefore;
        private IPauseState _pauseBefore;
        private VolumeSettings _volumeBefore;
        private AppliedControlSettingsOptions _controlOptionsBefore;
        private ControlSettings _controlsBefore;
        private Camera _camera;
        private KitHost _host;
        private Bootstrap _bootstrap;

        [SetUp]
        public void SetUp()
        {
            _timeScaleBefore = Time.timeScale;
            _pauseBefore = TimeScaleArbiter.Pause;
            _volumeBefore = AppliedVolumeSettings.Current;
            _controlOptionsBefore = AppliedControlSettings.Options;
            _controlsBefore = AppliedControlSettings.Current;

            _camera = new GameObject("Camera").AddComponent<Camera>();
            var root = new GameObject("Adv");
            _host = root.AddComponent<KitHost>();
            _host.HasTouchscreen = () => true;
            _bootstrap = root.AddComponent<Bootstrap>();
            _bootstrap.Wire(null, null, _camera);
            _bootstrap.UseSaves(new StorySaveSlots(new MemoryStorage(), new StorySaveSlotSpec(3, "host-slot-")));

            typeof(Bootstrap).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_bootstrap, null);
        }

        [TearDown]
        public void TearDown()
        {
            if (_bootstrap != null && _bootstrap.Settings != null)
            {
                _bootstrap.Settings.Close();
            }

            // OnDestroy が EditMode で走らないので、KitHost が購読した設定の知らせを直に外す。
            if (_host != null)
            {
                typeof(KitHost).GetMethod("Release", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_host, null);
            }

            _bootstrap?.Controls?.Dispose();
            foreach (var runner in Object.FindObjectsByType<SceneTransitionRunner>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(runner.gameObject);
            }

            if (_host != null)
            {
                Object.DestroyImmediate(_host.gameObject);
            }

            Object.DestroyImmediate(_camera.gameObject);
            TimeScaleArbiter.Pause = _pauseBefore;
            Time.timeScale = _timeScaleBefore;
            AppliedVolumeSettings.Apply(_volumeBefore);
            AppliedControlSettings.Configure(_controlOptionsBefore);
            AppliedControlSettings.Apply(_controlsBefore);
        }

        [Test]
        public void TheHostIsPreparedUnderTheKitNameWithoutHitStopOrTheEscapeScreen()
        {
            Assert.That(_bootstrap.Host, Is.SameAs(_host));
            Assert.That(_host.IsPrepared, Is.True);
            Assert.That(_host.Options.KeyPrefix, Is.EqualTo(Bootstrap.DefaultSettingsKeyPrefix));
            Assert.That(Bootstrap.DefaultSettingsKeyPrefix, Is.EqualTo("Adv"));
            Assert.That(_host.Options.Parts, Is.EqualTo(Bootstrap.HostParts));
            Assert.That(_host.Options.Uses(KitHostParts.HitStop), Is.False);
            Assert.That(_host.Options.Uses(KitHostParts.PauseScreen), Is.False, "the core screen opens with Esc, which is the case's cancel");
            Assert.That(_host.PauseScreen, Is.Null);
            Assert.That(_host.Actions, Is.SameAs(_bootstrap.Controls.Actions));

            Assert.That(_bootstrap.Settings, Is.SameAs(_host.PauseMenu));
            Assert.That(_bootstrap.Settings.Keys.Prefix, Is.EqualTo("Adv"));
            Assert.That(_bootstrap.Settings.Actions, Is.SameAs(_bootstrap.Controls.Actions));
            Assert.That(_bootstrap.SettingsPresenter, Is.Not.Null);
            Assert.That(_bootstrap.Sounds, Is.SameAs(_host.Sounds));
            Assert.That(_bootstrap.Feedback, Is.SameAs(_host.Feedback));
            Assert.That(_bootstrap.Music, Is.SameAs(_host.Music));
        }

        [Test]
        public void TheKitSoundsAndFeedbackAreReadFromTheDataFiles()
        {
            foreach (var key in SoundKeys.All)
            {
                Assert.That(_bootstrap.Sounds.Spec.Find(key), Is.Not.Null, key);
            }

            foreach (var key in FeedbackKeys.All)
            {
                Assert.That(_bootstrap.Feedback.Spec.Find(key), Is.Not.Null, key);
            }
        }

        [Test]
        public void TheTouchButtonsFollowTheKitTouchControls()
        {
            var tuning = Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath);
            var spec = TouchControlsJson.Parse(tuning.text, tuning.name);

            Assert.That(_host.TouchControls, Is.Not.Null);
            var buttons = _host.TouchControls.GetComponentsInChildren<TouchButton>(true);
            Assert.That(buttons.Select(b => b.ControlId), Is.EqualTo(spec.Buttons.Select(b => b.Id)));
            Assert.That(_host.TouchControls.GetComponentsInChildren<TouchStick>(true), Is.Empty);
            foreach (var button in buttons)
            {
                Assert.That(button.Actions, Is.SameAs(_bootstrap.Controls.Actions));
            }

            foreach (var button in spec.Buttons)
            {
                Assert.That(Controls.ActionNames, Does.Contain(button.Action), button.Id + " presses one of the kit's actions");
            }
        }

        [Test]
        public void TheTitlePlaysTheMenuMusic()
        {
            Assert.That(_bootstrap.IsAtTitle, Is.True);
            Assert.That(_bootstrap.Music.Cue, Is.EqualTo(MusicCue.Menu));
        }
    }
}

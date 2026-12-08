using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameKit.Runtime.Tests
{
    // ゲーム (シューターのキット) が入れた形式と演出の口は、テストの後に元へ戻す。
    public sealed class AppliedControlSettingsTests
    {
        private AppliedControlSettingsOptions _optionsBefore;
        private ControlSettings _currentBefore;
        private float _volumeBefore;

        [SetUp]
        public void SetUp()
        {
            _optionsBefore = AppliedControlSettings.Options;
            _currentBefore = AppliedControlSettings.Current;
            _volumeBefore = AudioListener.volume;
        }

        [TearDown]
        public void TearDown()
        {
            AppliedControlSettings.Configure(_optionsBefore);
            AppliedControlSettings.Apply(_currentBefore);
            AudioListener.volume = _volumeBefore;
        }

        // 全体の音量は VolumeSettings だけが持ち、感度などを変えても VolumeApplier が入れた音量を上書きしない。
        [Test]
        public void ChangingTheSensitivityLeavesTheMasterVolumeAlone()
        {
            AudioListener.volume = 0.3f;

            AppliedControlSettings.Apply(ControlSettings.Default.With(ControlValue.MouseSensitivity, 250));

            Assert.That(AudioListener.volume, Is.EqualTo(0.3f).Within(1e-6f));
        }

        [Test]
        public void TheGameHookRunsOnEveryApplyButChangedOnlyOnAChange()
        {
            var hooked = new List<ControlSettings>();
            var changed = new List<ControlSettings>();
            AppliedControlSettings.Configure(new AppliedControlSettingsOptions(_optionsBefore.Game, hooked.Add));
            AppliedControlSettings.Apply(ControlSettings.Default);
            hooked.Clear();
            AppliedControlSettings.Changed += changed.Add;
            try
            {
                var settings = ControlSettings.Default.With(ControlValue.CameraShakeIntensity, 20);
                AppliedControlSettings.Apply(settings);
                AppliedControlSettings.Apply(settings);

                Assert.That(hooked, Is.EqualTo(new[] { settings, settings }));
                Assert.That(changed, Is.EqualTo(new[] { settings }));
            }
            finally
            {
                AppliedControlSettings.Changed -= changed.Add;
            }
        }

        [Test]
        public void AThrowingGameHookIsLoggedAndTheSubscribersStillHear()
        {
            var changed = new List<ControlSettings>();
            AppliedControlSettings.Configure(new AppliedControlSettingsOptions(
                _optionsBefore.Game,
                _ => throw new InvalidOperationException("boom")));
            AppliedControlSettings.Changed += changed.Add;
            try
            {
                LogAssert.Expect(LogType.Error, new Regex(@"^\[Settings\] the game's settings hook threw: boom"));
                LogAssert.Expect(LogType.Exception, new Regex("boom"));

                var settings = ControlSettings.Default.With(ControlValue.FieldOfView, 70);
                AppliedControlSettings.Apply(settings);

                Assert.That(changed, Has.Count.EqualTo(1));
                Assert.That(AppliedControlSettings.Current, Is.SameAs(settings));
            }
            finally
            {
                AppliedControlSettings.Changed -= changed.Add;
            }
        }

        [Test]
        public void ConfiguringAnotherGameFormatReadsTheSavedSettingsAgainWithIt()
        {
            AppliedControlSettings.Configure(new AppliedControlSettingsOptions(ControlSettingsStoreTests.TestGameFormat.Instance));

            Assert.That(AppliedControlSettings.Options.Game, Is.SameAs(ControlSettingsStoreTests.TestGameFormat.Instance));
            Assert.That(AppliedControlSettings.Current.Game, Is.InstanceOf<ControlSettingsStoreTests.TestGameSettings>());
        }

        [Test]
        public void ConfiguringTheSameGameFormatKeepsTheSettingsInEffect()
        {
            var applied = ControlSettings.Default.With(ControlValue.UiScale, 130);
            AppliedControlSettings.Apply(applied);

            AppliedControlSettings.Configure(new AppliedControlSettingsOptions(_optionsBefore.Game, _optionsBefore.Apply, _optionsBefore.Defaults));

            Assert.That(AppliedControlSettings.Current, Is.SameAs(applied));
        }

        // 保存された値はプレイヤーごとに違うので、データから読んだ範囲で読み直したことを確かめる。
        [Test]
        public void ConfiguringOtherDataDefaultsReadsTheSavedSettingsAgainWithThem()
        {
            var defaults = ControlSettings.DefaultsFromJson("{\"uiScale\":{\"min\":90,\"max\":130,\"default\":110}}", out _);
            AppliedControlSettings.Apply(ControlSettings.Default);

            AppliedControlSettings.Configure(new AppliedControlSettingsOptions(_optionsBefore.Game, _optionsBefore.Apply, defaults));

            Assert.That(AppliedControlSettings.Options.Defaults, Is.SameAs(defaults));
            Assert.That(AppliedControlSettings.Current.Range(ControlValue.UiScale), Is.EqualTo(new ControlValueRange(90, 130, 110)));
        }

        [Test]
        public void TheSinkReadsAndAppliesTheSettingsInEffect()
        {
            var settings = ControlSettings.Default.WithShowSubtitles(true);

            AppliedControlSettings.Sink.Apply(settings);

            Assert.That(AppliedControlSettings.Sink.Current, Is.SameAs(settings));
            Assert.That(AppliedControlSettings.Current, Is.SameAs(settings));
        }

        [Test]
        public void RejectsMissingArguments()
        {
            Assert.Throws<ArgumentNullException>(() => AppliedControlSettings.Apply(null));
            Assert.Throws<ArgumentNullException>(() => AppliedControlSettings.Configure(null));
            Assert.That(AppliedControlSettingsOptions.Default.Game, Is.Null);
            Assert.That(AppliedControlSettingsOptions.Default.Apply, Is.Null);
            Assert.That(AppliedControlSettingsOptions.Default.Defaults, Is.Null);
        }
    }
}

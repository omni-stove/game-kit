using System;
using System.Text.RegularExpressions;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Shooter.Core;
using Shooter.Runtime;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shooter.Tests.EditMode
{
    public sealed class ShooterControlSettingsStoreTests
    {
        // 前の版のシューターが書いた保存。照準の感度・視野角・ADS の感度・エイムアシスト・字幕・色覚を変えてある。
        private const string _versionFourteen =
            "{\"version\":14,\"keyboardMouse\":{\"sprint\":\"toggle\",\"crouch\":\"hold\",\"aim\":\"hold\"}," +
            "\"gamepad\":{\"sprint\":\"toggle\",\"crouch\":\"toggle\",\"aim\":\"toggle\"}," +
            "\"mouseSensitivity\":180,\"gamepadSensitivity\":100,\"adsSensitivity\":60," +
            "\"fieldOfView\":85,\"masterVolume\":100,\"effectsVolume\":100,\"cameraShake\":100,\"viewmodelMotion\":100," +
            "\"showBlood\":true,\"invertLookY\":false,\"stickDeadzone\":125,\"rumble\":true,\"rumbleStrength\":100,\"showNetStats\":false," +
            "\"colorPalette\":\"redGreen\",\"showSubtitles\":true,\"aimAssist\":false," +
            "\"quickMatchRegion\":\"auto\",\"telemetryConsent\":false," +
            "\"gyro\":false,\"gyroSensitivity\":100,\"gyroAimOnly\":false,\"invertGyroY\":false," +
            "\"uiScale\":100,\"musicVolume\":100}";

        private ControlSettingsStore _store;

        [SetUp]
        public void SetUp()
        {
            // 本物の設定 (DefaultKey) を壊さないよう、テストごとに別のキーを使う。
            _store = ControlSettingsInstaller.CreateStore("Shooter.Tests.ControlSettings." + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(_store.Key);
            PlayerPrefs.Save();
        }

        [Test]
        public void TheStoreReadsAndWritesTheShooterValues()
        {
            Assert.That(_store.Game, Is.SameAs(ShooterControlSettings.Format));
            Assert.That(_store.Defaults, Is.EqualTo(ShooterControlSettings.DefaultControlSettings));
            Assert.That(ControlSettingsInstaller.CreateStore().Key, Is.EqualTo(ControlSettingsStore.DefaultKey));
        }

        [Test]
        public void TouchSharesTheGamepadHoldModes()
        {
            var shooter = ShooterControlSettings.Default;

            Assert.That(shooter.Get(InputDeviceKind.Touch, HoldAction.Sprint), Is.EqualTo(HoldMode.Toggle));
            Assert.That(shooter.Get(InputDeviceKind.Touch, HoldAction.Crouch), Is.EqualTo(HoldMode.Toggle));
            Assert.That(shooter.Get(InputDeviceKind.Touch, HoldAction.Aim), Is.EqualTo(HoldMode.Hold));

            var changed = shooter.With(InputDeviceKind.Touch, HoldAction.Crouch, HoldMode.Hold);

            Assert.That(changed.Get(InputDeviceKind.Gamepad, HoldAction.Crouch), Is.EqualTo(HoldMode.Hold));
            Assert.That(changed, Is.EqualTo(shooter.With(InputDeviceKind.Gamepad, HoldAction.Crouch, HoldMode.Hold)));
            Assert.That(ShooterControlSettings.DefaultControlSettings.LookSensitivity(InputDeviceKind.Touch), Is.EqualTo(1f));
        }

        [Test]
        public void VersionFourteenDataLoadsSilentlyWithEveryValueItHad()
        {
            PlayerPrefs.SetString(_store.Key, _versionFourteen);

            var loaded = _store.Load();

            Assert.That(loaded.Get(ControlValue.MouseSensitivity), Is.EqualTo(180));
            Assert.That(loaded.FieldOfView, Is.EqualTo(85f));
            Assert.That(loaded.Shooter().Get(ShooterControlValue.AdsSensitivity), Is.EqualTo(60));
            Assert.That(loaded.Shooter().AimAssist, Is.False);
            Assert.That(loaded.ShowSubtitles, Is.True);
            Assert.That(loaded.Palette, Is.EqualTo(ColorPalette.RedGreen));
            Assert.That(loaded.Shooter().Get(InputDeviceKind.KeyboardMouse, HoldAction.Sprint), Is.EqualTo(HoldMode.Toggle));
            Assert.That(loaded.Shooter().Get(InputDeviceKind.Gamepad, HoldAction.Aim), Is.EqualTo(HoldMode.Toggle));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void VersionFourteenDataIsRewrittenInTheCurrentVersionOnTheNextSave()
        {
            PlayerPrefs.SetString(_store.Key, _versionFourteen);
            var loaded = _store.Load();

            _store.Save(loaded.WithUiScale(90));

            var saved = PlayerPrefs.GetString(_store.Key);
            Assert.That(saved, Does.StartWith("{\"version\":17,"));
            Assert.That(saved, Does.Contain("\"game\":{\"keyboardMouse\":{\"sprint\":\"toggle\""));
            Assert.That(saved, Does.Contain("\"adsSensitivity\":60,\"viewmodelMotion\":100,\"showBlood\":true,\"aimAssist\":false"));
            Assert.That(saved, Does.Not.Contain("Volume"), "the volumes are kept only by VolumeSettings");
            Assert.That(_store.Load(), Is.EqualTo(loaded.WithUiScale(90)));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void SavesTheShooterValuesAndLoadsThemBackAfterARestart()
        {
            var settings = ShooterControlSettings.DefaultControlSettings
                .With(ControlValue.FieldOfView, 70)
                .WithShooter(s => s
                    .With(InputDeviceKind.KeyboardMouse, HoldAction.Crouch, HoldMode.Toggle)
                    .With(ShooterControlValue.AdsSensitivity, 140)
                    .With(ShooterControlValue.ViewmodelMotionIntensity, 20)
                    .WithShowBlood(false)
                    .WithAimAssist(false)
                    .WithGyroAimOnly(true));

            _store.Save(settings);

            Assert.That(ControlSettingsInstaller.CreateStore(_store.Key).Load(), Is.EqualTo(settings));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ReadsVersionOneDataSilentlyWithItsModes()
        {
            PlayerPrefs.SetString(
                _store.Key,
                "{\"version\":1,\"keyboardMouse\":{\"sprint\":\"toggle\",\"crouch\":\"hold\",\"aim\":\"toggle\"}," +
                "\"gamepad\":{\"sprint\":\"hold\",\"crouch\":\"toggle\",\"aim\":\"hold\"}}");

            var shooter = _store.Load().Shooter();

            Assert.That(shooter.Get(InputDeviceKind.KeyboardMouse, HoldAction.Sprint), Is.EqualTo(HoldMode.Toggle));
            Assert.That(shooter.Get(InputDeviceKind.KeyboardMouse, HoldAction.Aim), Is.EqualTo(HoldMode.Toggle));
            Assert.That(shooter.Get(InputDeviceKind.Gamepad, HoldAction.Sprint), Is.EqualTo(HoldMode.Hold));
            Assert.That(shooter.Get(ShooterControlValue.AdsSensitivity), Is.EqualTo(100));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void BrokenOrMissingShooterEntriesFallBackOneByOneWithAWarningEach()
        {
            PlayerPrefs.SetString(
                _store.Key,
                "{\"version\":1,\"keyboardMouse\":{\"sprint\":\"toggle\",\"crouch\":\"sometimes\"}," +
                "\"gamepad\":{\"sprint\":\"hold\",\"crouch\":\"toggle\",\"aim\":\"toggle\"}}");
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Input\] .*keyboardMouse\.crouch"));
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Input\] .*keyboardMouse\.aim"));

            var shooter = _store.Load().Shooter();

            Assert.That(shooter.Get(InputDeviceKind.KeyboardMouse, HoldAction.Sprint), Is.EqualTo(HoldMode.Toggle));
            Assert.That(shooter.Get(InputDeviceKind.KeyboardMouse, HoldAction.Crouch), Is.EqualTo(HoldMode.Hold));
            Assert.That(shooter.Get(InputDeviceKind.KeyboardMouse, HoldAction.Aim), Is.EqualTo(HoldMode.Hold));
            Assert.That(shooter.Get(InputDeviceKind.Gamepad, HoldAction.Aim), Is.EqualTo(HoldMode.Toggle));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ABrokenShooterValueInTheCurrentVersionIsReportedUnderGame()
        {
            var json = ShooterControlSettings.DefaultControlSettings.WithShooter(s => s.WithShowBlood(false)).ToJson()
                .Replace("\"aimAssist\":true", "\"aimAssist\":0");
            PlayerPrefs.SetString(_store.Key, json);
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Input\] .*'game\.aimAssist' must be true or false but was 0"));

            var loaded = _store.Load();

            Assert.That(loaded.Shooter().AimAssist, Is.True, "the default");
            Assert.That(loaded.Shooter().ShowBlood, Is.False, "the saved value");
            LogAssert.NoUnexpectedReceived();
        }
    }
}

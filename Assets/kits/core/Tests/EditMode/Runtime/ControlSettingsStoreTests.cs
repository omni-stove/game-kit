using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameKit.Runtime.Tests
{
    public sealed class ControlSettingsStoreTests
    {
        private const string _versionFourteen =
            "{\"version\":14,\"keyboardMouse\":{\"sprint\":\"toggle\",\"crouch\":\"hold\",\"aim\":\"hold\"}," +
            "\"gamepad\":{\"sprint\":\"toggle\",\"crouch\":\"toggle\",\"aim\":\"hold\"}," +
            "\"mouseSensitivity\":150,\"gamepadSensitivity\":100,\"adsSensitivity\":70," +
            "\"fieldOfView\":75,\"masterVolume\":100,\"effectsVolume\":100,\"cameraShake\":100,\"viewmodelMotion\":100," +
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
            _store = new ControlSettingsStore("GameKit.Tests.ControlSettings." + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(_store.Key);
            PlayerPrefs.Save();
        }

        [Test]
        public void LoadsDefaultsSilentlyBeforeTheFirstSave()
        {
            Assert.That(_store.Load(), Is.EqualTo(_store.Defaults));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void WithoutAGameFormatTheDefaultsAreTheKitDefaults()
        {
            Assert.That(_store.Game, Is.Null);
            Assert.That(_store.Defaults, Is.SameAs(ControlSettings.Default));
        }

        [Test]
        public void WithAGameFormatTheDefaultsCarryTheGameDefaults()
        {
            var store = new ControlSettingsStore(_store.Key, TestGameFormat.Instance);

            Assert.That(store.Game, Is.SameAs(TestGameFormat.Instance));
            Assert.That(store.Defaults.Game, Is.EqualTo(new TestGameSettings(TestGameFormat.DefaultLevel)));
            Assert.That(store.Defaults.WithGame(null), Is.EqualTo(ControlSettings.Default));
        }

        [Test]
        public void ANewSaveStartsFromTheDataDefaults()
        {
            var store = new ControlSettingsStore(_store.Key, defaults: DataDefaults());

            var loaded = store.Load();

            Assert.That(loaded.FieldOfView, Is.EqualTo(75f));
            Assert.That(loaded, Is.SameAs(store.Defaults));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void MissingSavedValuesAreFilledFromTheDataDefaults()
        {
            var store = new ControlSettingsStore(_store.Key, defaults: DataDefaults());
            var saved = ControlSettings.Default.With(ControlValue.MouseSensitivity, 150).ToJson().Replace("\"fieldOfView\":60,", string.Empty);
            PlayerPrefs.SetString(store.Key, saved);
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Input\] .*missing 'fieldOfView'"));

            var loaded = store.Load();

            Assert.That(loaded.FieldOfView, Is.EqualTo(75f));
            Assert.That(loaded.Get(ControlValue.MouseSensitivity), Is.EqualTo(150));
        }

        [Test]
        public void SavedValuesAreClampedToTheDataRanges()
        {
            var store = new ControlSettingsStore(_store.Key, defaults: DataDefaults());
            PlayerPrefs.SetString(store.Key, ControlSettings.Default.WithUiScale(150).ToJson());
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Input\] .*'uiScale' 150 is outside 90 to 130; using 130"));

            Assert.That(store.Load().UiScale, Is.EqualTo(1.3f));
        }

        [Test]
        public void WithAGameFormatTheDataDefaultsCarryTheGameDefaults()
        {
            var store = new ControlSettingsStore(_store.Key, TestGameFormat.Instance, DataDefaults());

            Assert.That(store.Defaults.FieldOfView, Is.EqualTo(75f));
            Assert.That(store.Defaults.Game, Is.EqualTo(new TestGameSettings(TestGameFormat.DefaultLevel)));
            Assert.That(store.Load(), Is.SameAs(store.Defaults));
        }

        [Test]
        public void TheLanguageStoreCarriesOverFromTheDefaultKey()
        {
            Assert.That(LanguagePreferenceStore.DefaultLegacyKey, Is.EqualTo(ControlSettingsStore.DefaultKey));
            Assert.That(new LanguagePreferenceStore().LegacyKey, Is.EqualTo(ControlSettingsStore.DefaultKey));
        }

        [Test]
        public void SavesToPlayerPrefsAndLoadsItBack()
        {
            var settings = ControlSettings.Default.With(ControlValue.FieldOfView, 80).WithPalette(ColorPalette.BlueYellow);

            _store.Save(settings);

            Assert.That(PlayerPrefs.HasKey(_store.Key), Is.True);
            Assert.That(PlayerPrefs.GetString(_store.Key), Is.EqualTo(settings.ToJson()));
            Assert.That(new ControlSettingsStore(_store.Key).Load(), Is.EqualTo(settings));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void SavesTheColorVisionModeUnderAccessibilityAndLoadsItBack()
        {
            var settings = ControlSettings.Default.WithAccessibility(
                AccessibilitySettings.Default.WithColorVision(ColorVisionMode.Protan));

            _store.Save(settings);

            Assert.That(PlayerPrefs.GetString(_store.Key), Does.Contain("\"holdModes\":{},\"colorVision\":\"protan\"}"));
            Assert.That(new ControlSettingsStore(_store.Key).Load().Accessibility.ColorVision, Is.EqualTo(ColorVisionMode.Protan));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void SavesTheGameSectionAndLoadsItBackWithTheGameFormat()
        {
            var store = new ControlSettingsStore(_store.Key, TestGameFormat.Instance);
            var settings = store.Defaults.With(ControlValue.MouseSensitivity, 200).WithGame(new TestGameSettings(9));

            store.Save(settings);

            Assert.That(PlayerPrefs.GetString(_store.Key), Does.EndWith(",\"game\":{\"level\":9}}"));
            Assert.That(new ControlSettingsStore(_store.Key, TestGameFormat.Instance).Load(), Is.EqualTo(settings));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AStoreWithoutTheGameFormatReadsTheCommonValuesAndLeavesTheGameSectionAlone()
        {
            new ControlSettingsStore(_store.Key, TestGameFormat.Instance)
                .Save(ControlSettings.Default.With(ControlValue.UiScale, 120).WithGame(new TestGameSettings(9)));

            var loaded = _store.Load();

            Assert.That(loaded.Get(ControlValue.UiScale), Is.EqualTo(120));
            Assert.That(loaded.Game, Is.Null);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void SaveReplacesTheEarlierValue()
        {
            _store.Save(ControlSettings.Default.With(ControlValue.CameraShakeIntensity, 10));

            _store.Save(ControlSettings.Default);

            Assert.That(_store.Load(), Is.EqualTo(ControlSettings.Default));
        }

        [Test]
        public void DeleteRemovesTheKey()
        {
            _store.Save(ControlSettings.Default.With(ControlValue.CameraShakeIntensity, 10));

            _store.Delete();

            Assert.That(PlayerPrefs.HasKey(_store.Key), Is.False);
            Assert.That(_store.Load(), Is.EqualTo(_store.Defaults));
        }

        [Test]
        public void BrokenTextFallsBackToDefaultsWithAWarning()
        {
            PlayerPrefs.SetString(_store.Key, "{not json");
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Input\] control settings '.*': not valid JSON"));

            Assert.That(_store.Load(), Is.EqualTo(_store.Defaults));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ValueOfAnotherTypeFallsBackToDefaultsWithAWarning()
        {
            PlayerPrefs.SetInt(_store.Key, 1);
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Input\] "));

            Assert.That(_store.Load(), Is.EqualTo(_store.Defaults));
        }

        [Test]
        public void ValueOutsideTheRangeIsClampedWithAWarning()
        {
            PlayerPrefs.SetString(_store.Key, ControlSettings.Default.ToJson().Replace("\"fieldOfView\":60", "\"fieldOfView\":150"));
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Input\] .*'fieldOfView' 150 is outside 60 to 90; using 90"));

            var loaded = _store.Load();

            Assert.That(loaded.Get(ControlValue.FieldOfView), Is.EqualTo(90));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void VersionFourteenIsReadWithItsGameValuesAndRewrittenInTheCurrentVersion()
        {
            PlayerPrefs.SetString(
                _store.Key,
                "{\"version\":14,\"mouseSensitivity\":150,\"gamepadSensitivity\":100,\"legacyLevel\":7," +
                "\"fieldOfView\":75,\"masterVolume\":100,\"effectsVolume\":100,\"cameraShake\":100," +
                "\"invertLookY\":false,\"stickDeadzone\":125,\"rumble\":true,\"rumbleStrength\":100,\"showNetStats\":false," +
                "\"colorPalette\":\"redGreen\",\"showSubtitles\":true,\"quickMatchRegion\":\"auto\",\"telemetryConsent\":false," +
                "\"gyro\":false,\"gyroSensitivity\":100,\"invertGyroY\":false,\"uiScale\":100,\"musicVolume\":100}");
            var store = new ControlSettingsStore(_store.Key, TestGameFormat.Instance);

            var loaded = store.Load();

            Assert.That(loaded.Get(ControlValue.MouseSensitivity), Is.EqualTo(150));
            Assert.That(loaded.FieldOfView, Is.EqualTo(75f));
            Assert.That(loaded.Palette, Is.EqualTo(ColorPalette.RedGreen));
            Assert.That(loaded.ShowSubtitles, Is.True);
            Assert.That(loaded.Game, Is.EqualTo(new TestGameSettings(7)));

            store.Save(loaded);

            var saved = PlayerPrefs.GetString(_store.Key);
            Assert.That(saved, Does.StartWith("{\"version\":17,"));
            Assert.That(saved, Does.Contain("\"game\":{\"level\":7}"));
            Assert.That(saved, Does.Not.Contain("legacyLevel"));
            Assert.That(store.Load(), Is.EqualTo(loaded));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void VersionFourteenWithoutTheGameFormatKeepsTheCommonValuesAndWarnsAboutTheGameKeys()
        {
            PlayerPrefs.SetString(_store.Key, _versionFourteen);
            LogAssert.Expect(LogType.Warning, new Regex(@"ignored unknown key 'keyboardMouse'"));
            LogAssert.Expect(LogType.Warning, new Regex(@"ignored unknown key 'gamepad'"));
            LogAssert.Expect(LogType.Warning, new Regex(@"ignored unknown key 'adsSensitivity'"));
            LogAssert.Expect(LogType.Warning, new Regex(@"ignored unknown key 'viewmodelMotion'"));
            LogAssert.Expect(LogType.Warning, new Regex(@"ignored unknown key 'showBlood'"));
            LogAssert.Expect(LogType.Warning, new Regex(@"ignored unknown key 'aimAssist'"));
            LogAssert.Expect(LogType.Warning, new Regex(@"ignored unknown key 'gyroAimOnly'"));

            var loaded = _store.Load();

            Assert.That(loaded.Get(ControlValue.MouseSensitivity), Is.EqualTo(150));
            Assert.That(loaded.Palette, Is.EqualTo(ColorPalette.RedGreen));
            Assert.That(loaded.Game, Is.Null);
            LogAssert.NoUnexpectedReceived();
        }

        [TestCase("ja")]
        [TestCase("fr")]
        public void TheLanguageOfVersionSevenDataIsSkippedSilentlyAndDroppedOnTheNextSave(string code)
        {
            // 言語を game 側に移す前のゲームが書いた形式。言語の読み移しは LanguagePreferenceStore がする。
            PlayerPrefs.SetString(
                _store.Key,
                "{\"version\":7,\"mouseSensitivity\":100,\"gamepadSensitivity\":100,\"fieldOfView\":60," +
                "\"masterVolume\":30,\"effectsVolume\":100,\"cameraShake\":100,\"showNetStats\":false," +
                "\"colorPalette\":\"redGreen\",\"showSubtitles\":false,\"language\":\"" + code + "\"}");

            var loaded = _store.Load();
            _store.Save(loaded);

            Assert.That(loaded, Is.EqualTo(ControlSettings.Default.WithPalette(ColorPalette.RedGreen)));
            Assert.That(
                PlayerPrefs.GetString(_store.Key),
                Does.Contain("\"version\":17").And.Not.Contain("language").And.Not.Contain("masterVolume"),
                "the volume is kept only by VolumeSettings, so the old volume is dropped too");
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ALanguageInTheCurrentVersionIsAnUnknownKey()
        {
            var json = ControlSettings.Default.ToJson();
            PlayerPrefs.SetString(_store.Key, json.Insert(json.Length - 1, ",\"language\":\"ja\""));
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Input\] .*ignored unknown key 'language'"));

            Assert.That(_store.Load(), Is.EqualTo(ControlSettings.Default));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AMissingGameSectionFallsBackToTheGameDefaultsWithAWarning()
        {
            PlayerPrefs.SetString(_store.Key, ControlSettings.Default.With(ControlValue.UiScale, 120).ToJson());
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Input\] .*missing 'game'"));

            var loaded = new ControlSettingsStore(_store.Key, TestGameFormat.Instance).Load();

            Assert.That(loaded.Get(ControlValue.UiScale), Is.EqualTo(120));
            Assert.That(loaded.Game, Is.EqualTo(new TestGameSettings(TestGameFormat.DefaultLevel)));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void RejectsInvalidArguments()
        {
            Assert.Throws<ArgumentNullException>(() => new ControlSettingsStore(null));
            Assert.Throws<ArgumentException>(() => new ControlSettingsStore(string.Empty));
            Assert.Throws<ArgumentNullException>(() => _store.Save(null));
        }

        [Test]
        public void UsesTheKeyFromTheShooterKitByDefault()
        {
            Assert.That(new ControlSettingsStore().Key, Is.EqualTo("Shooter.ControlSettings"));
        }

        internal sealed class TestGameSettings : IGameControlSettings, IEquatable<TestGameSettings>
        {
            public TestGameSettings(int level)
            {
                Level = level;
            }

            public int Level { get; }

            public void WriteJson(StringBuilder builder)
            {
                builder.Append('{');
                ControlSettingsJson.AppendAmount(builder, "level", Level);
                builder.Append('}');
            }

            public bool Equals(TestGameSettings other)
            {
                return other != null && other.Level == Level;
            }

            public override bool Equals(object obj)
            {
                return Equals(obj as TestGameSettings);
            }

            public override int GetHashCode()
            {
                return Level;
            }
        }

        private static ControlSettings DataDefaults()
        {
            var defaults = ControlSettings.DefaultsFromJson(
                "{\"fieldOfView\":{\"default\":75},\"uiScale\":{\"min\":90,\"max\":130}}",
                out var problems);
            Assert.That(problems, Is.Empty);
            return defaults;
        }

        // 版 3 から版 14 までは根に "legacyLevel" を書いていた、という体のゲームの形式。
        internal sealed class TestGameFormat : IGameControlSettingsFormat
        {
            public const int DefaultLevel = 5;

            private static readonly ControlValueRange _range = new ControlValueRange(0, 10, DefaultLevel);

            public static TestGameFormat Instance { get; } = new TestGameFormat();

            public IGameControlSettings Defaults { get; } = new TestGameSettings(DefaultLevel);

            public IGameControlSettings Read(IReadOnlyDictionary<string, object> fields, int version, string path, ICollection<string> problems)
            {
                if (version >= ControlSettings.GameSectionVersion)
                {
                    ControlSettingsJson.ReportUnknownKeys(fields, key => key == "level", path, problems);
                    return new TestGameSettings(ControlSettingsJson.ReadAmount(fields, "level", path, _range, DefaultLevel, problems));
                }

                return version >= 3
                    ? new TestGameSettings(ControlSettingsJson.ReadAmount(fields, "legacyLevel", path, _range, DefaultLevel, problems))
                    : Defaults;
            }

            public bool IsLegacyRootKey(string key, int version)
            {
                return key == "legacyLevel" && version >= 3 && version < ControlSettings.GameSectionVersion;
            }
        }
    }
}

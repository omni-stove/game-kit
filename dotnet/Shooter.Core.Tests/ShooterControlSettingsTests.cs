using System;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    public sealed class ShooterControlSettingsTests
    {
        private const string _section =
            "{'keyboardMouse':{'sprint':'hold','crouch':'hold','aim':'hold'}," +
            "'gamepad':{'sprint':'toggle','crouch':'toggle','aim':'hold'}," +
            "'adsSensitivity':100,'viewmodelMotion':100,'showBlood':true,'aimAssist':true,'gyroAimOnly':false}";

        // シューターのキットが版 14 で書いていた形式。照準の感度・視野角・ADS の感度・エイムアシスト・字幕・色覚を変えてある。
        private const string _versionFourteen =
            "{'version':14,'keyboardMouse':{'sprint':'toggle','crouch':'hold','aim':'toggle'}," +
            "'gamepad':{'sprint':'hold','crouch':'toggle','aim':'hold'}," +
            "'mouseSensitivity':150,'gamepadSensitivity':80,'adsSensitivity':120," +
            "'fieldOfView':75,'masterVolume':40,'effectsVolume':90,'cameraShake':30,'viewmodelMotion':60," +
            "'showBlood':false,'invertLookY':true,'stickDeadzone':200,'rumble':false,'rumbleStrength':50,'showNetStats':true," +
            "'colorPalette':'blueYellow','showSubtitles':true,'aimAssist':false," +
            "'quickMatchRegion':'asia','telemetryConsent':true," +
            "'gyro':true,'gyroSensitivity':150,'gyroAimOnly':true,'invertGyroY':true," +
            "'uiScale':120,'musicVolume':70}";

        private const string _versionOne =
            "{'version':1,'keyboardMouse':{'sprint':'toggle','crouch':'hold','aim':'toggle'}," +
            "'gamepad':{'sprint':'hold','crouch':'toggle','aim':'toggle'}}";

        private static readonly InputDeviceKind[] _devices = { InputDeviceKind.KeyboardMouse, InputDeviceKind.Gamepad };
        private static readonly HoldAction[] _actions = { HoldAction.Sprint, HoldAction.Crouch, HoldAction.Aim };

        [TestCase(InputDeviceKind.KeyboardMouse, HoldAction.Sprint, HoldMode.Hold)]
        [TestCase(InputDeviceKind.KeyboardMouse, HoldAction.Crouch, HoldMode.Hold)]
        [TestCase(InputDeviceKind.KeyboardMouse, HoldAction.Aim, HoldMode.Hold)]
        [TestCase(InputDeviceKind.Gamepad, HoldAction.Sprint, HoldMode.Toggle)]
        [TestCase(InputDeviceKind.Gamepad, HoldAction.Crouch, HoldMode.Toggle)]
        [TestCase(InputDeviceKind.Gamepad, HoldAction.Aim, HoldMode.Hold)]
        public void DefaultModes(InputDeviceKind device, HoldAction action, HoldMode expected)
        {
            Assert.That(ShooterControlSettings.Default.Get(device, action), Is.EqualTo(expected));
        }

        [Test]
        public void DefaultsKeepTheShooterAsItWasBeforeSettings()
        {
            var settings = ShooterControlSettings.Default;

            Assert.That(settings.AdsSensitivity, Is.EqualTo(1f));
            Assert.That(settings.ViewmodelMotionIntensity, Is.EqualTo(1f));
            Assert.That(settings.ShowBlood, Is.True);
            Assert.That(settings.AimAssist, Is.True);
            Assert.That(settings.GyroAimOnly, Is.False);
            Assert.That(ShooterControlSettings.Format.Defaults, Is.SameAs(settings));
            Assert.That(ShooterControlSettings.DefaultControlSettings.Game, Is.SameAs(settings));
            Assert.That(ShooterControlSettings.DefaultControlSettings.WithGame(null), Is.EqualTo(ControlSettings.Default));
        }

        [TestCase(ShooterControlValue.AdsSensitivity, 10, 200, 100)]
        [TestCase(ShooterControlValue.ViewmodelMotionIntensity, 0, 100, 100)]
        public void ValueRangesAndDefaults(ShooterControlValue value, int min, int max, int expectedDefault)
        {
            var range = ShooterControlSettings.RangeOf(value);

            Assert.That(range.Min, Is.EqualTo(min));
            Assert.That(range.Max, Is.EqualTo(max));
            Assert.That(range.Default, Is.EqualTo(expectedDefault));
            Assert.That(ShooterControlSettings.Default.Get(value), Is.EqualTo(expectedDefault));
        }

        [Test]
        public void ListsEveryShooterValueOnce()
        {
            Assert.That(ShooterControlSettings.Values, Is.EquivalentTo(Enum.GetValues<ShooterControlValue>()));
        }

        [Test]
        public void WithModeChangesOnlyOneEntry()
        {
            var changed = ShooterControlSettings.Default.With(InputDeviceKind.Gamepad, HoldAction.Aim, HoldMode.Toggle);

            foreach (var device in _devices)
            {
                foreach (var action in _actions)
                {
                    var expected = device == InputDeviceKind.Gamepad && action == HoldAction.Aim
                        ? HoldMode.Toggle
                        : ShooterControlSettings.Default.Get(device, action);
                    Assert.That(changed.Get(device, action), Is.EqualTo(expected), $"{device} {action}");
                }
            }

            Assert.That(changed, Is.Not.EqualTo(ShooterControlSettings.Default));
            Assert.That(changed.With(InputDeviceKind.Gamepad, HoldAction.Aim, HoldMode.Hold), Is.EqualTo(ShooterControlSettings.Default));
        }

        [Test]
        public void WithTheSameEntryReturnsTheSameSettings()
        {
            var settings = ShooterControlSettings.Default;

            Assert.That(settings.With(InputDeviceKind.KeyboardMouse, HoldAction.Sprint, HoldMode.Hold), Is.SameAs(settings));
            Assert.That(settings.With(ShooterControlValue.AdsSensitivity, 100), Is.SameAs(settings));
            Assert.That(settings.WithShowBlood(true), Is.SameAs(settings));
            Assert.That(settings.WithAimAssist(true), Is.SameAs(settings));
            Assert.That(settings.WithGyroAimOnly(false), Is.SameAs(settings));
        }

        [Test]
        public void RejectsUnknownEnumValues()
        {
            var settings = ShooterControlSettings.Default;

            Assert.Throws<ArgumentOutOfRangeException>(() => settings.Get((InputDeviceKind)99, HoldAction.Sprint));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.Get(InputDeviceKind.Gamepad, (HoldAction)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.With(InputDeviceKind.Gamepad, HoldAction.Aim, (HoldMode)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.Get((ShooterControlValue)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => ShooterControlSettings.RangeOf((ShooterControlValue)99));
        }

        [TestCase(ShooterControlValue.AdsSensitivity, 9)]
        [TestCase(ShooterControlValue.AdsSensitivity, 201)]
        [TestCase(ShooterControlValue.ViewmodelMotionIntensity, -1)]
        [TestCase(ShooterControlValue.ViewmodelMotionIntensity, 101)]
        public void WithValueRejectsValuesOutsideTheRange(ShooterControlValue value, int amount)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ShooterControlSettings.Default.With(value, amount));
        }

        [Test]
        public void ValuesAreFractionsOfOne()
        {
            var settings = ShooterControlSettings.Default
                .With(ShooterControlValue.AdsSensitivity, 150)
                .With(ShooterControlValue.ViewmodelMotionIntensity, 25);

            Assert.That(settings.AdsSensitivity, Is.EqualTo(1.5f));
            Assert.That(settings.ViewmodelMotionIntensity, Is.EqualTo(0.25f));
        }

        [Test]
        public void TheFlagsChangeOneByOne()
        {
            var noBlood = ShooterControlSettings.Default.WithShowBlood(false);
            var noAssist = noBlood.WithAimAssist(false);
            var aimOnly = noAssist.WithGyroAimOnly(true);

            Assert.That(noBlood.ShowBlood, Is.False);
            Assert.That(noBlood.AimAssist, Is.True);
            Assert.That(noAssist.ShowBlood, Is.False);
            Assert.That(noAssist.AimAssist, Is.False);
            Assert.That(noAssist.GyroAimOnly, Is.False);
            Assert.That(aimOnly.GyroAimOnly, Is.True);
            Assert.That(aimOnly.Get(InputDeviceKind.Gamepad, HoldAction.Sprint), Is.EqualTo(HoldMode.Toggle));
        }

        [TestCase(false, false, false, false)]
        [TestCase(false, true, true, false)]
        [TestCase(true, false, false, true)]
        [TestCase(true, false, true, true)]
        [TestCase(true, true, false, false)]
        [TestCase(true, true, true, true)]
        public void TheGyroTurnsTheViewOnlyWhenOnAndWhileAimingIfAimOnly(bool enabled, bool aimOnly, bool aiming, bool expected)
        {
            var settings = ShooterControlSettings.DefaultControlSettings
                .WithGyroEnabled(enabled)
                .WithShooter(s => s.WithGyroAimOnly(aimOnly));

            Assert.That(settings.IsGyroActive(aiming), Is.EqualTo(expected));
            Assert.That(settings.Shooter().IsGyroActive(settings, aiming), Is.EqualTo(expected));
        }

        [Test]
        public void SettingsWithoutTheShooterValuesReadTheShooterDefaults()
        {
            Assert.That(ControlSettings.Default.Shooter(), Is.SameAs(ShooterControlSettings.Default));
            Assert.That(ControlSettings.Default.WithGyroEnabled(true).IsGyroActive(false), Is.True);
        }

        [Test]
        public void WithShooterKeepsTheCommonValues()
        {
            var common = ControlSettings.Default.With(ControlValue.FieldOfView, 80).WithPalette(ColorPalette.RedGreen);

            var changed = common.WithShooter(s => s.WithAimAssist(false));

            Assert.That(changed.FieldOfView, Is.EqualTo(80f));
            Assert.That(changed.Palette, Is.EqualTo(ColorPalette.RedGreen));
            Assert.That(changed.Shooter().AimAssist, Is.False);
            Assert.That(changed.WithShooter(ShooterControlSettings.Default).Shooter(), Is.SameAs(ShooterControlSettings.Default));
        }

        [Test]
        public void TheExtensionsRejectMissingArguments()
        {
            Assert.Throws<ArgumentNullException>(() => ((ControlSettings)null).Shooter());
            Assert.Throws<ArgumentNullException>(() => ControlSettings.Default.WithShooter((ShooterControlSettings)null));
            Assert.Throws<ArgumentNullException>(() => ControlSettings.Default.WithShooter((Func<ShooterControlSettings, ShooterControlSettings>)null));
            Assert.Throws<ArgumentNullException>(() => ShooterControlSettings.Default.IsGyroActive(null, true));
        }

        [Test]
        public void WritesTheShooterValuesInAFixedFormat()
        {
            Assert.That(ShooterControlSettings.Default.ToJson(), Is.EqualTo(Json(_section)));
            Assert.That(ShooterControlSettings.Default.ToString(), Is.EqualTo(Json(_section)));
        }

        [Test]
        public void WritesTheWholeDefaultsInTheCurrentVersionWithTheShooterValuesUnderGame()
        {
            Assert.That(
                ShooterControlSettings.DefaultControlSettings.ToJson(),
                Is.EqualTo(Json(
                    "{'version':17,'mouseSensitivity':100,'gamepadSensitivity':100,'fieldOfView':60,'masterVolume':100,'effectsVolume':100," +
                    "'cameraShake':100,'stickDeadzone':125,'rumbleStrength':100,'uiScale':100,'musicVolume':100," +
                    "'invertLookY':false,'rumble':true,'gyro':false,'gyroSensitivity':100,'invertGyroY':false," +
                    "'showNetStats':false,'colorPalette':'standard','showSubtitles':false,'quickMatchRegion':'auto','telemetryConsent':false," +
                    "'accessibility':{'subtitleSize':100,'subtitleBackground':60,'textScale':100,'reducedMotionScale':25," +
                    "'reduceMotion':false,'holdModes':{},'colorVision':'none'}," +
                    "'game':" + _section + "}")));
        }

        [Test]
        public void RoundTripsEveryShooterEntry()
        {
            foreach (var device in _devices)
            {
                foreach (var action in _actions)
                {
                    var current = ShooterControlSettings.Default.Get(device, action);
                    var flipped = current == HoldMode.Hold ? HoldMode.Toggle : HoldMode.Hold;
                    var settings = ShooterControlSettings.DefaultControlSettings.WithShooter(s => s.With(device, action, flipped));

                    var loaded = ControlSettings.FromJson(settings.ToJson(), ShooterControlSettings.Format, out var problems);

                    Assert.That(problems, Is.Empty);
                    Assert.That(loaded, Is.EqualTo(settings), $"{device} {action}");
                }
            }

            var values = ShooterControlSettings.DefaultControlSettings.WithShooter(s => s
                .With(ShooterControlValue.AdsSensitivity, 10)
                .With(ShooterControlValue.ViewmodelMotionIntensity, 0)
                .WithShowBlood(false)
                .WithAimAssist(false)
                .WithGyroAimOnly(true));
            var reloaded = ControlSettings.FromJson(values.ToJson(), ShooterControlSettings.Format, out var valueProblems);

            Assert.That(valueProblems, Is.Empty);
            Assert.That(reloaded, Is.EqualTo(values));
            Assert.That(reloaded.GetHashCode(), Is.EqualTo(values.GetHashCode()));
        }

        [Test]
        public void ReadsVersionFourteenWithEveryValueAsItWas()
        {
            var loaded = ControlSettings.FromJson(Json(_versionFourteen), ShooterControlSettings.Format, out var problems);
            var shooter = loaded.Shooter();

            Assert.That(problems, Is.Empty);
            Assert.That(loaded.Get(ControlValue.MouseSensitivity), Is.EqualTo(150));
            Assert.That(loaded.Get(ControlValue.GamepadSensitivity), Is.EqualTo(80));
            Assert.That(loaded.FieldOfView, Is.EqualTo(75f));
            Assert.That(loaded.Get(ControlValue.MasterVolume), Is.EqualTo(40));
            Assert.That(loaded.Get(ControlValue.EffectsVolume), Is.EqualTo(90));
            Assert.That(loaded.Get(ControlValue.MusicVolume), Is.EqualTo(70));
            Assert.That(loaded.Get(ControlValue.CameraShakeIntensity), Is.EqualTo(30));
            Assert.That(loaded.InvertLookY, Is.True);
            Assert.That(loaded.Get(ControlValue.StickDeadzone), Is.EqualTo(200));
            Assert.That(loaded.RumbleEnabled, Is.False);
            Assert.That(loaded.Get(ControlValue.RumbleStrength), Is.EqualTo(50));
            Assert.That(loaded.ShowNetStats, Is.True);
            Assert.That(loaded.Palette, Is.EqualTo(ColorPalette.BlueYellow));
            Assert.That(loaded.ShowSubtitles, Is.True);
            Assert.That(loaded.QuickMatchRegion, Is.EqualTo("asia"));
            Assert.That(loaded.TelemetryConsent, Is.True);
            Assert.That(loaded.GyroEnabled, Is.True);
            Assert.That(loaded.GyroSensitivityPercent, Is.EqualTo(150));
            Assert.That(loaded.InvertGyroY, Is.True);
            Assert.That(loaded.Get(ControlValue.UiScale), Is.EqualTo(120));
            Assert.That(shooter.Get(ShooterControlValue.AdsSensitivity), Is.EqualTo(120));
            Assert.That(shooter.Get(ShooterControlValue.ViewmodelMotionIntensity), Is.EqualTo(60));
            Assert.That(shooter.ShowBlood, Is.False);
            Assert.That(shooter.AimAssist, Is.False);
            Assert.That(shooter.GyroAimOnly, Is.True);
            Assert.That(shooter.Get(InputDeviceKind.KeyboardMouse, HoldAction.Sprint), Is.EqualTo(HoldMode.Toggle));
            Assert.That(shooter.Get(InputDeviceKind.KeyboardMouse, HoldAction.Aim), Is.EqualTo(HoldMode.Toggle));
            Assert.That(shooter.Get(InputDeviceKind.Gamepad, HoldAction.Sprint), Is.EqualTo(HoldMode.Hold));
        }

        [Test]
        public void VersionFourteenSavedAgainIsWrittenInTheCurrentVersionAndReadsBackTheSame()
        {
            var loaded = ControlSettings.FromJson(Json(_versionFourteen), ShooterControlSettings.Format, out _);

            var saved = loaded.ToJson();
            var reloaded = ControlSettings.FromJson(saved, ShooterControlSettings.Format, out var problems);

            Assert.That(saved, Does.StartWith("{\"version\":17,"));
            Assert.That(saved, Does.Contain(
                "\"game\":{\"keyboardMouse\":{\"sprint\":\"toggle\",\"crouch\":\"hold\",\"aim\":\"toggle\"}," +
                "\"gamepad\":{\"sprint\":\"hold\",\"crouch\":\"toggle\",\"aim\":\"hold\"}," +
                "\"adsSensitivity\":120,\"viewmodelMotion\":60,\"showBlood\":false,\"aimAssist\":false,\"gyroAimOnly\":true}"));
            Assert.That(problems, Is.Empty);
            Assert.That(reloaded, Is.EqualTo(loaded));
        }

        [Test]
        public void ReadsVersionOneWithItsModesAndDefaultValues()
        {
            var loaded = ControlSettings.FromJson(Json(_versionOne), ShooterControlSettings.Format, out var problems);

            Assert.That(problems, Is.Empty);
            Assert.That(loaded.Shooter(), Is.EqualTo(ShooterControlSettings.Default
                .With(InputDeviceKind.KeyboardMouse, HoldAction.Sprint, HoldMode.Toggle)
                .With(InputDeviceKind.KeyboardMouse, HoldAction.Aim, HoldMode.Toggle)
                .With(InputDeviceKind.Gamepad, HoldAction.Sprint, HoldMode.Hold)
                .With(InputDeviceKind.Gamepad, HoldAction.Aim, HoldMode.Toggle)));
            Assert.That(loaded.WithGame(null), Is.EqualTo(ControlSettings.Default));
        }

        [Test]
        public void ReadsHandWrittenVersionTwoWithTheAdsSensitivity()
        {
            var json = Json(
                "{'version':2,'keyboardMouse':{'sprint':'hold','crouch':'hold','aim':'hold'}," +
                "'gamepad':{'sprint':'toggle','crouch':'toggle','aim':'hold'}," +
                "'mouseSensitivity':150,'gamepadSensitivity':80,'adsSensitivity':120," +
                "'fieldOfView':75,'masterVolume':40,'effectsVolume':0}");

            var loaded = ControlSettings.FromJson(json, ShooterControlSettings.Format, out var problems);

            Assert.That(problems, Is.Empty);
            Assert.That(loaded.Shooter().AdsSensitivity, Is.EqualTo(1.2f));
            Assert.That(loaded.Shooter().ViewmodelMotionIntensity, Is.EqualTo(1f), "written from version 7");
            Assert.That(loaded.FieldOfView, Is.EqualTo(75f));
        }

        [TestCase(6, "showBlood")]
        [TestCase(6, "viewmodelMotion")]
        [TestCase(8, "aimAssist")]
        [TestCase(11, "gyroAimOnly")]
        public void AShooterKeyFromALaterVersionIsUnknownInAnEarlierOne(int version, string key)
        {
            var json = Json(_versionOne.Replace("'version':1", "'version':" + version.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",'" + key + "':true"));

            ControlSettings.FromJson(json, ShooterControlSettings.Format, out var problems);

            Assert.That(problems, Has.Member("ignored unknown key '" + key + "'"));
        }

        [TestCase(1)]
        [TestCase(6)]
        [TestCase(8)]
        [TestCase(11)]
        [TestCase(14)]
        public void TheShooterKeysOfAnOldVersionAreNotReportedAsUnknown(int version)
        {
            Assert.That(ShooterControlSettings.Format.IsLegacyRootKey("keyboardMouse", version), Is.True);
            Assert.That(ShooterControlSettings.Format.IsLegacyRootKey("gamepad", version), Is.True);
            Assert.That(ShooterControlSettings.Format.IsLegacyRootKey("adsSensitivity", version), Is.EqualTo(version >= 2));
            Assert.That(ShooterControlSettings.Format.IsLegacyRootKey("showBlood", version), Is.EqualTo(version >= 7));
            Assert.That(ShooterControlSettings.Format.IsLegacyRootKey("viewmodelMotion", version), Is.EqualTo(version >= 7));
            Assert.That(ShooterControlSettings.Format.IsLegacyRootKey("aimAssist", version), Is.EqualTo(version >= 9));
            Assert.That(ShooterControlSettings.Format.IsLegacyRootKey("gyroAimOnly", version), Is.EqualTo(version >= 12));
            Assert.That(ShooterControlSettings.Format.IsLegacyRootKey("mouseSensitivity", version), Is.False);
        }

        [Test]
        public void TheShooterKeysAreUnderGameFromVersionFifteen()
        {
            Assert.That(ShooterControlSettings.Format.IsLegacyRootKey("keyboardMouse", 15), Is.False);
            Assert.That(ShooterControlSettings.Format.IsLegacyRootKey("aimAssist", 15), Is.False);

            var json = ShooterControlSettings.DefaultControlSettings.ToJson();
            var rootAimAssist = json.Insert(json.Length - 1, ",\"aimAssist\":false");
            var loaded = ControlSettings.FromJson(rootAimAssist, ShooterControlSettings.Format, out var problems);

            Assert.That(problems, Is.EqualTo(Problems("ignored unknown key 'aimAssist'")));
            Assert.That(loaded.Shooter().AimAssist, Is.True);
        }

        [TestCase("'sprint':'hold',", "", "missing 'game.keyboardMouse.sprint'")]
        [TestCase("'sprint':'hold'", "'sprint':'run'", "'game.keyboardMouse.sprint' must be \"hold\" or \"toggle\" but was \"run\"")]
        [TestCase("'crouch':'hold','aim':'hold'}", "'crouch':'hold','aim':'hold','lean':'hold'}", "ignored unknown key 'game.keyboardMouse.lean'")]
        [TestCase("'adsSensitivity':100", "'adsSensitivity':500", "'game.adsSensitivity' 500 is outside 10 to 200; using 200")]
        [TestCase("'showBlood':true", "'showBlood':'yes'", "'game.showBlood' must be true or false but was \"yes\"")]
        [TestCase(",'gyroAimOnly':false", "", "missing 'game.gyroAimOnly'")]
        [TestCase("'gyroAimOnly':false}", "'gyroAimOnly':false,'lean':1}", "ignored unknown key 'game.lean'")]
        public void ABrokenShooterEntryFallsBackOnlyForThatEntry(string from, string to, string reported)
        {
            var section = _section.Replace("'aimAssist':true", "'aimAssist':false");
            var json = ShooterControlSettings.DefaultControlSettings.ToJson().Replace(Json(_section), Json(section.Replace(from, to)));

            var loaded = ControlSettings.FromJson(json, ShooterControlSettings.Format, out var problems);

            Assert.That(problems, Is.EqualTo(Problems(reported)));
            Assert.That(loaded.Shooter().AimAssist, Is.False, "the other entries are read");
        }

        [Test]
        public void ABrokenDeviceInVersionFourteenFallsBackOnlyForThatDevice()
        {
            var json = Json(_versionFourteen.Replace("'gamepad':{'sprint':'hold','crouch':'toggle','aim':'hold'}", "'gamepad':'toggle'"));

            var loaded = ControlSettings.FromJson(json, ShooterControlSettings.Format, out var problems);

            Assert.That(problems, Is.EqualTo(Problems("'gamepad' must be an object")));
            Assert.That(loaded.Shooter().Get(InputDeviceKind.Gamepad, HoldAction.Sprint), Is.EqualTo(HoldMode.Toggle), "the default");
            Assert.That(loaded.Shooter().Get(InputDeviceKind.KeyboardMouse, HoldAction.Sprint), Is.EqualTo(HoldMode.Toggle), "the saved value");
            Assert.That(loaded.Shooter().AimAssist, Is.False);
        }

        [Test]
        public void AMissingAdsSensitivityInVersionFourteenIsReportedAndFallsBack()
        {
            var json = Json(_versionFourteen.Replace("'adsSensitivity':120,", string.Empty));

            var loaded = ControlSettings.FromJson(json, ShooterControlSettings.Format, out var problems);

            Assert.That(problems, Is.EqualTo(Problems("missing 'adsSensitivity'")));
            Assert.That(loaded.Shooter().AdsSensitivity, Is.EqualTo(1f));
            Assert.That(loaded.FieldOfView, Is.EqualTo(75f));
        }

        [Test]
        public void EqualityAndHashIncludeEveryShooterEntry()
        {
            var a = ShooterControlSettings.Default.With(ShooterControlValue.ViewmodelMotionIntensity, 40).WithGyroAimOnly(true);
            var b = ShooterControlSettings.Default.WithGyroAimOnly(true).With(ShooterControlValue.ViewmodelMotionIntensity, 40);

            Assert.That(a, Is.EqualTo(b));
            Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
            Assert.That(a, Is.Not.EqualTo(b.WithShowBlood(false)));
            Assert.That(a, Is.Not.EqualTo(b.With(InputDeviceKind.KeyboardMouse, HoldAction.Crouch, HoldMode.Toggle)));
            Assert.That(a, Is.Not.EqualTo(null));
            Assert.That(
                ShooterControlSettings.DefaultControlSettings.WithShooter(a),
                Is.Not.EqualTo(ShooterControlSettings.DefaultControlSettings));
        }

        [Test]
        public void TheFormatRejectsMissingArguments()
        {
            var problems = new System.Collections.Generic.List<string>();
            var fields = new System.Collections.Generic.Dictionary<string, object>();

            Assert.Throws<ArgumentNullException>(() => ShooterControlSettings.Format.Read(null, 15, "game.", problems));
            Assert.Throws<ArgumentNullException>(() => ShooterControlSettings.Format.Read(fields, 15, "game.", null));
            Assert.Throws<ArgumentNullException>(() => ShooterControlSettings.Default.WriteJson(null));
        }

        private static string Json(string text)
        {
            return text.Replace('\'', '"');
        }

        // 定数配列を直接渡すと CA1861 になるので params で受ける
        private static string[] Problems(params string[] problems)
        {
            return problems;
        }
    }
}

using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class ControlSettingsTests
    {
        private const string _defaults =
            "{'version':17,'mouseSensitivity':100,'gamepadSensitivity':100,'fieldOfView':60," +
            "'cameraShake':100,'stickDeadzone':125,'rumbleStrength':100,'uiScale':100," +
            "'invertLookY':false,'rumble':true,'gyro':false,'gyroSensitivity':100,'invertGyroY':false," +
            "'showNetStats':false,'colorPalette':'standard','showSubtitles':false,'quickMatchRegion':'auto','telemetryConsent':false," +
            "'accessibility':{'subtitleSize':100,'subtitleBackground':60,'textScale':100,'reducedMotionScale':25," +
            "'reduceMotion':false,'holdModes':{},'colorVision':'none'}}";

        // シューターのキットが版 14 で書いていた保存のうち、どのジャンルでも使う値だけ。
        private const string _versionFourteen =
            "{'version':14,'mouseSensitivity':150,'gamepadSensitivity':80,'fieldOfView':75,'masterVolume':40,'effectsVolume':0," +
            "'cameraShake':30,'invertLookY':true,'stickDeadzone':200,'rumble':false,'rumbleStrength':60,'showNetStats':true," +
            "'colorPalette':'redGreen','showSubtitles':true,'quickMatchRegion':'asia','telemetryConsent':true," +
            "'gyro':true,'gyroSensitivity':150,'invertGyroY':true,'uiScale':120,'musicVolume':70}";

        [Test]
        public void DefaultsKeepTheViewAsItWasBeforeSettings()
        {
            var settings = ControlSettings.Default;

            Assert.That(settings.LookSensitivity(InputDeviceKind.KeyboardMouse), Is.EqualTo(1f));
            Assert.That(settings.LookSensitivity(InputDeviceKind.Gamepad), Is.EqualTo(1f));
            Assert.That(settings.FieldOfView, Is.EqualTo(60f));
            Assert.That(settings.CameraShakeIntensity, Is.EqualTo(1f));
            Assert.That(settings.UiScale, Is.EqualTo(1f));
            Assert.That(settings.StickDeadzone, Is.EqualTo(0.125f));
            Assert.That(settings.RumbleEnabled, Is.True);
            Assert.That(settings.RumbleStrength, Is.EqualTo(1f));
            Assert.That(settings.InvertLookY, Is.False);
            Assert.That(settings.ShowNetStats, Is.False);
            Assert.That(settings.Palette, Is.EqualTo(ColorPalette.Standard));
            Assert.That(settings.ShowSubtitles, Is.False);
            Assert.That(settings.QuickMatchRegion, Is.EqualTo(ControlSettings.AutoRegion));
            Assert.That(settings.PrefersAnyRegion, Is.True);
            Assert.That(settings.TelemetryConsent, Is.False);
            Assert.That(settings.GyroEnabled, Is.False);
            Assert.That(settings.GyroSensitivityPercent, Is.EqualTo(100));
            Assert.That(settings.InvertGyroY, Is.False);
            Assert.That(settings.Game, Is.Null);
        }

        [TestCase(ControlValue.MouseSensitivity, 10, 500, 100)]
        [TestCase(ControlValue.GamepadSensitivity, 10, 500, 100)]
        [TestCase(ControlValue.FieldOfView, 60, 90, 60)]
        [TestCase(ControlValue.CameraShakeIntensity, 0, 100, 100)]
        [TestCase(ControlValue.StickDeadzone, 0, 500, 125)]
        [TestCase(ControlValue.RumbleStrength, 0, 100, 100)]
        [TestCase(ControlValue.UiScale, 80, 150, 100)]
        public void ValueRangesAndDefaults(ControlValue value, int min, int max, int expectedDefault)
        {
            var range = ControlSettings.RangeOf(value);

            Assert.That(range.Min, Is.EqualTo(min));
            Assert.That(range.Max, Is.EqualTo(max));
            Assert.That(range.Default, Is.EqualTo(expectedDefault));
            Assert.That(ControlSettings.Default.Get(value), Is.EqualTo(expectedDefault));
        }

        [Test]
        public void ListsEveryValueOnce()
        {
            // Unity の .NET には Enum.GetValues<TEnum>() が無いので、dotnet でだけ出る CA2263 を止める
#pragma warning disable CA2263
            Assert.That(ControlSettings.Values, Is.EquivalentTo(Enum.GetValues(typeof(ControlValue))));
#pragma warning restore CA2263
            Assert.That(ControlSettings.Values, Is.Unique);
        }

        [Test]
        public void WithValueChangesOnlyThatValue()
        {
            var changed = ControlSettings.Default.With(ControlValue.FieldOfView, 80);

            Assert.That(changed.FieldOfView, Is.EqualTo(80f));
            foreach (var value in ControlSettings.Values)
            {
                if (value != ControlValue.FieldOfView)
                {
                    Assert.That(changed.Get(value), Is.EqualTo(ControlSettings.Default.Get(value)), value.ToString());
                }
            }

            Assert.That(ControlSettings.Default.FieldOfView, Is.EqualTo(60f), "the defaults are not changed");
        }

        [Test]
        public void WithTheSameValueReturnsTheSameSettings()
        {
            Assert.That(ControlSettings.Default.With(ControlValue.CameraShakeIntensity, 100), Is.SameAs(ControlSettings.Default));
            Assert.That(ControlSettings.Default.WithShowSubtitles(false), Is.SameAs(ControlSettings.Default));
            Assert.That(ControlSettings.Default.WithGame(null), Is.SameAs(ControlSettings.Default));
        }

        [TestCase(ControlValue.MouseSensitivity, 9)]
        [TestCase(ControlValue.MouseSensitivity, 501)]
        [TestCase(ControlValue.FieldOfView, 59)]
        [TestCase(ControlValue.FieldOfView, 91)]
        [TestCase(ControlValue.CameraShakeIntensity, -1)]
        [TestCase(ControlValue.CameraShakeIntensity, 101)]
        [TestCase(ControlValue.StickDeadzone, 501)]
        [TestCase(ControlValue.RumbleStrength, 101)]
        [TestCase(ControlValue.UiScale, 79)]
        public void WithValueRejectsValuesOutsideTheRange(ControlValue value, int amount)
        {
            var thrown = Assert.Throws<ArgumentOutOfRangeException>(() => ControlSettings.Default.With(value, amount));

            Assert.That(thrown.Message, Does.Contain("must be between"));
        }

        [Test]
        public void DataDefaultsChangeTheRangesAndDefaultsOfTheirValues()
        {
            var defaults = ControlSettings.DefaultsFromJson(
                Json("{'fieldOfView':{'default':75},'uiScale':{'min':90,'max':130,'default':110}," +
                     "'mouseSensitivity':{'min':20,'max':300,'default':150},'stickDeadzone':{'max':300,'default':200}," +
                     "'gyroSensitivity':{'min':50,'max':200,'default':80}}"),
                out var problems);

            Assert.That(problems, Is.Empty);
            Assert.That(defaults.FieldOfView, Is.EqualTo(75f));
            Assert.That(defaults.Range(ControlValue.FieldOfView), Is.EqualTo(new ControlValueRange(60, 90, 75)));
            Assert.That(defaults.UiScale, Is.EqualTo(1.1f));
            Assert.That(defaults.Range(ControlValue.UiScale), Is.EqualTo(new ControlValueRange(90, 130, 110)));
            Assert.That(defaults.Get(ControlValue.MouseSensitivity), Is.EqualTo(150));
            Assert.That(defaults.Range(ControlValue.MouseSensitivity), Is.EqualTo(new ControlValueRange(20, 300, 150)));
            Assert.That(defaults.StickDeadzone, Is.EqualTo(0.2f));
            Assert.That(defaults.Range(ControlValue.StickDeadzone), Is.EqualTo(new ControlValueRange(0, 300, 200)));
            Assert.That(defaults.GyroSensitivityPercent, Is.EqualTo(80));
            Assert.That(defaults.GyroRange, Is.EqualTo(new ControlValueRange(50, 200, 80)));
            Assert.That(defaults.Get(ControlValue.GamepadSensitivity), Is.EqualTo(100), "values the data leaves out keep the kit defaults");
            Assert.That(defaults.Range(ControlValue.GamepadSensitivity), Is.EqualTo(ControlSettings.RangeOf(ControlValue.GamepadSensitivity)));
            Assert.That(defaults.GyroEnabled, Is.False);
            Assert.That(defaults.Game, Is.Null);
            Assert.That(ControlSettings.Default.FieldOfView, Is.EqualTo(60f), "the kit defaults are not changed");
            Assert.That(ControlSettings.RangeOf(ControlValue.UiScale), Is.EqualTo(new ControlValueRange(80, 150, 100)));
        }

        [Test]
        public void EmptyDataDefaultsAreTheKitDefaults()
        {
            var defaults = ControlSettings.DefaultsFromJson("{}", out var problems);

            Assert.That(problems, Is.Empty);
            Assert.That(defaults, Is.EqualTo(ControlSettings.Default));
            foreach (var value in ControlSettings.Values)
            {
                Assert.That(defaults.Range(value), Is.EqualTo(ControlSettings.RangeOf(value)), value.ToString());
            }

            Assert.That(defaults.GyroRange, Is.EqualTo(ControlSettings.GyroSensitivityRange));
        }

        [Test]
        public void BrokenDataDefaultsKeepTheKitRangesAndSayWhy()
        {
            var defaults = ControlSettings.DefaultsFromJson(
                Json("{'fieldOfView':{'default':95},'uiScale':{'min':'big'},'stickDeadzone':3,'rumbleStrength':{'max':50,'step':5},'zoom':{}}"),
                out var problems);

            Assert.That(
                problems,
                Is.EqualTo(Problems(
                    "ignored unknown key 'zoom'",
                    "'fieldOfView' needs min <= default <= max but was 60, 95, 90; using 60, 60, 90",
                    "'stickDeadzone' must be an object but was 3",
                    "ignored unknown key 'rumbleStrength.step'",
                    "'rumbleStrength' needs min <= default <= max but was 0, 100, 50; using 0, 100, 100",
                    "'uiScale.min' must be an integer but was \"big\"; using the built-in range")));
            Assert.That(defaults, Is.EqualTo(ControlSettings.Default));
            Assert.That(defaults.Range(ControlValue.FieldOfView), Is.EqualTo(ControlSettings.RangeOf(ControlValue.FieldOfView)));
        }

        [Test]
        public void UnreadableDataDefaultsAreTheKitDefaults()
        {
            Assert.That(ControlSettings.DefaultsFromJson("{", out var broken), Is.SameAs(ControlSettings.Default));
            Assert.That(broken, Has.Count.EqualTo(1));
            Assert.That(ControlSettings.DefaultsFromJson("[]", out var notObject), Is.SameAs(ControlSettings.Default));
            Assert.That(notObject, Is.EqualTo(Problems("the root must be an object")));
            Assert.Throws<ArgumentNullException>(() => ControlSettings.DefaultsFromJson(null, out _));
        }

        [Test]
        public void SettingsFromDataDefaultsCheckValuesAgainstTheDataRanges()
        {
            var defaults = ControlSettings.DefaultsFromJson(
                Json("{'uiScale':{'min':90,'max':130},'gyroSensitivity':{'max':200}}"), out _);

            Assert.That(defaults.WithUiScale(130).UiScale, Is.EqualTo(1.3f));
            Assert.Throws<ArgumentOutOfRangeException>(() => defaults.WithUiScale(140));
            Assert.Throws<ArgumentOutOfRangeException>(() => defaults.WithUiScale(85));
            Assert.Throws<ArgumentOutOfRangeException>(() => defaults.WithGyroSensitivity(250));
            Assert.That(defaults.WithUiScale(120).Range(ControlValue.UiScale), Is.EqualTo(new ControlValueRange(90, 130, 100)));
            Assert.That(ControlSettings.Default.WithUiScale(140).UiScale, Is.EqualTo(1.4f), "the kit defaults keep the kit range");
        }

        [Test]
        public void ReadingWithDataDefaultsFillsMissingValuesFromThem()
        {
            var defaults = ControlSettings.DefaultsFromJson(Json("{'fieldOfView':{'default':75},'gyroSensitivity':{'default':120}}"), out _);
            var saved = Json(
                "{'version':17,'mouseSensitivity':150,'gamepadSensitivity':100," +
                "'cameraShake':100,'stickDeadzone':125,'rumbleStrength':100,'uiScale':100," +
                "'invertLookY':false,'rumble':true,'gyro':false,'invertGyroY':false," +
                "'showNetStats':false,'colorPalette':'standard','showSubtitles':false,'quickMatchRegion':'auto','telemetryConsent':false," +
                "'accessibility':{'subtitleSize':100,'subtitleBackground':60,'textScale':100,'reducedMotionScale':25," +
                "'reduceMotion':false,'holdModes':{},'colorVision':'none'}}");

            var settings = ControlSettings.FromJson(saved, defaults, null, out var problems);

            Assert.That(problems, Is.EqualTo(Problems("missing 'fieldOfView'", "missing 'gyroSensitivity'")));
            Assert.That(settings.FieldOfView, Is.EqualTo(75f));
            Assert.That(settings.GyroSensitivityPercent, Is.EqualTo(120));
            Assert.That(settings.Get(ControlValue.MouseSensitivity), Is.EqualTo(150));
            Assert.That(settings.Range(ControlValue.FieldOfView), Is.EqualTo(new ControlValueRange(60, 90, 75)));
        }

        [Test]
        public void ReadingWithDataDefaultsClampsToTheDataRanges()
        {
            var defaults = ControlSettings.DefaultsFromJson(Json("{'fieldOfView':{'min':70,'max':80,'default':75}}"), out _);

            var settings = ControlSettings.FromJson(Json(_defaults.Replace("'fieldOfView':60", "'fieldOfView':90")), defaults, null, out var problems);

            Assert.That(problems, Is.EqualTo(Problems("'fieldOfView' 90 is outside 70 to 80; using 80")));
            Assert.That(settings.FieldOfView, Is.EqualTo(80f));
        }

        [Test]
        public void UnreadableSavesFallBackToTheDataDefaults()
        {
            var defaults = ControlSettings.DefaultsFromJson(Json("{'fieldOfView':{'default':75}}"), out _);

            Assert.That(ControlSettings.FromJson("{", defaults, null, out _), Is.SameAs(defaults));
            Assert.That(ControlSettings.FromJson("{}", defaults, null, out _).FieldOfView, Is.EqualTo(75f));
            Assert.Throws<ArgumentNullException>(() => ControlSettings.FromJson("{}", null, null, out _));
        }

        [Test]
        public void ReadingWithAGameFormatAddsTheGameDefaultsToTheDataDefaults()
        {
            var defaults = ControlSettings.DefaultsFromJson(Json("{'fieldOfView':{'default':75}}"), out _);

            var settings = ControlSettings.FromJson("{", defaults, TestGameControlSettingsFormat.Instance, out _);

            Assert.That(settings.FieldOfView, Is.EqualTo(75f));
            Assert.That(settings.Game, Is.EqualTo(TestGameControlSettingsFormat.Instance.Defaults));
        }

        [Test]
        public void TouchTurnsWithTheGamepadSensitivity()
        {
            var settings = ControlSettings.Default.With(ControlValue.GamepadSensitivity, 250).With(ControlValue.MouseSensitivity, 50);

            Assert.That(settings.LookSensitivity(InputDeviceKind.Touch), Is.EqualTo(2.5f));
            Assert.That(settings.LookSensitivity(InputDeviceKind.Gamepad), Is.EqualTo(2.5f));
            Assert.That(settings.LookSensitivity(InputDeviceKind.KeyboardMouse), Is.EqualTo(0.5f));
        }

        [Test]
        public void RejectsValuesThatAreNotCommon()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ControlSettings.Default.With((ControlValue)99, 100));
            Assert.Throws<ArgumentOutOfRangeException>(() => ControlSettings.Default.Get((ControlValue)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => ControlSettings.RangeOf((ControlValue)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => ControlSettings.Default.LookSensitivity((InputDeviceKind)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => ControlSettings.Default.WithPalette((ColorPalette)99));
        }

        [Test]
        public void WritesTheDefaultsInAFixedFormatWithoutAGameSection()
        {
            Assert.That(ControlSettings.Default.ToJson(), Is.EqualTo(Json(_defaults)));
            Assert.That(ControlSettings.Default.ToString(), Is.EqualTo(ControlSettings.Default.ToJson()));
        }

        [Test]
        public void WritesTheGameValuesUnderTheGameKeyLast()
        {
            var settings = ControlSettings.Default.WithGame(new TestGameControlSettings(7));

            Assert.That(settings.ToJson(), Is.EqualTo(Json(WithRootEntry(",'game':{'level':7}"))));
        }

        [Test]
        public void RoundTripsEveryValueAndFlag()
        {
            var settings = ControlSettings.Default
                .With(ControlValue.MouseSensitivity, 250)
                .With(ControlValue.GamepadSensitivity, 40)
                .With(ControlValue.FieldOfView, 90)
                .With(ControlValue.CameraShakeIntensity, 10)
                .WithStickDeadzone(300)
                .WithRumbleStrength(20)
                .WithUiScale(150)
                .WithInvertLookY(true)
                .WithRumbleEnabled(false)
                .WithGyroEnabled(true)
                .WithGyroSensitivity(320)
                .WithInvertGyroY(true)
                .WithShowNetStats(true)
                .WithPalette(ColorPalette.BlueYellow)
                .WithShowSubtitles(true)
                .WithQuickMatchRegion("eu-west-2")
                .WithTelemetryConsent(true);

            var loaded = ControlSettings.FromJson(settings.ToJson(), out var problems);

            Assert.That(problems, Is.Empty);
            Assert.That(loaded, Is.EqualTo(settings));
            Assert.That(loaded.GetHashCode(), Is.EqualTo(settings.GetHashCode()));
        }

        [TestCase(ColorPalette.Standard, "standard")]
        [TestCase(ColorPalette.RedGreen, "redGreen")]
        [TestCase(ColorPalette.BlueYellow, "blueYellow")]
        public void RoundTripsThePaletteByItsSavedName(ColorPalette palette, string name)
        {
            var settings = ControlSettings.Default.WithPalette(palette);

            Assert.That(settings.ToJson(), Does.Contain("\"colorPalette\":\"" + name + "\""));
            Assert.That(ControlSettings.FromJson(settings.ToJson(), out _).Palette, Is.EqualTo(palette));
        }

        [Test]
        public void RoundTripsTheGameValuesWithTheGameFormat()
        {
            var settings = ControlSettings.Default.WithUiScale(90).WithGame(new TestGameControlSettings(2));
            var format = new TestGameControlSettingsFormat();

            var loaded = ControlSettings.FromJson(settings.ToJson(), format, out var problems);

            Assert.That(problems, Is.Empty);
            Assert.That(loaded, Is.EqualTo(settings));
            Assert.That(format.LastVersion, Is.EqualTo(17));
            Assert.That(format.LastPath, Is.EqualTo("game."));
        }

        [Test]
        public void WithoutTheGameFormatTheGameSectionIsSkippedSilently()
        {
            var json = ControlSettings.Default.WithUiScale(90).WithGame(new TestGameControlSettings(2)).ToJson();

            var loaded = ControlSettings.FromJson(json, out var problems);

            Assert.That(problems, Is.Empty);
            Assert.That(loaded, Is.EqualTo(ControlSettings.Default.WithUiScale(90)));
            Assert.That(loaded.Game, Is.Null);
        }

        [Test]
        public void AMissingGameSectionGivesTheGameDefaults()
        {
            var loaded = ControlSettings.FromJson(Json(_defaults), TestGameControlSettingsFormat.Instance, out var problems);

            Assert.That(problems, Is.EqualTo(Problems("missing 'game'")));
            Assert.That(loaded.Game, Is.EqualTo(TestGameControlSettingsFormat.Instance.Defaults));
        }

        [TestCase("'game':7", "7")]
        [TestCase("'game':[]", "an array")]
        [TestCase("'game':'level'", "\"level\"")]
        public void AGameSectionThatIsNotAnObjectGivesTheGameDefaults(string game, string described)
        {
            var json = Json(WithRootEntry("," + game));

            var loaded = ControlSettings.FromJson(json, TestGameControlSettingsFormat.Instance, out var problems);

            Assert.That(problems, Is.EqualTo(Problems("'game' must be an object but was " + described)));
            Assert.That(loaded.Game, Is.EqualTo(TestGameControlSettingsFormat.Instance.Defaults));
            Assert.That(loaded.WithGame(null), Is.EqualTo(ControlSettings.Default));
        }

        [Test]
        public void TheGameReportsItsProblemsUnderTheGameKey()
        {
            var json = Json(WithRootEntry(",'game':{'level':40,'speed':1}"));

            var loaded = ControlSettings.FromJson(json, TestGameControlSettingsFormat.Instance, out var problems);

            Assert.That(problems, Is.EqualTo(Problems("ignored unknown key 'game.speed'", "'game.level' 40 is outside 0 to 10; using 10")));
            Assert.That(loaded.Game, Is.EqualTo(new TestGameControlSettings(10)));
        }

        [Test]
        public void ReadsVersionFourteenWithEveryCommonValue()
        {
            var loaded = ControlSettings.FromJson(Json(_versionFourteen), out var problems);

            Assert.That(problems, Is.Empty);
            Assert.That(loaded.LookSensitivity(InputDeviceKind.KeyboardMouse), Is.EqualTo(1.5f));
            Assert.That(loaded.LookSensitivity(InputDeviceKind.Gamepad), Is.EqualTo(0.8f));
            Assert.That(loaded.FieldOfView, Is.EqualTo(75f));
            Assert.That(loaded.CameraShakeIntensity, Is.EqualTo(0.3f));
            Assert.That(loaded.InvertLookY, Is.True);
            Assert.That(loaded.StickDeadzone, Is.EqualTo(0.2f));
            Assert.That(loaded.RumbleEnabled, Is.False);
            Assert.That(loaded.RumbleStrength, Is.EqualTo(0.6f));
            Assert.That(loaded.ShowNetStats, Is.True);
            Assert.That(loaded.Palette, Is.EqualTo(ColorPalette.RedGreen));
            Assert.That(loaded.ShowSubtitles, Is.True);
            Assert.That(loaded.QuickMatchRegion, Is.EqualTo("asia"));
            Assert.That(loaded.TelemetryConsent, Is.True);
            Assert.That(loaded.GyroEnabled, Is.True);
            Assert.That(loaded.GyroSensitivityPercent, Is.EqualTo(150));
            Assert.That(loaded.InvertGyroY, Is.True);
            Assert.That(loaded.UiScale, Is.EqualTo(1.2f));
        }

        [Test]
        public void VersionFourteenGivesTheGameItsRootAndKeepsItsKeysFromBeingReported()
        {
            var json = Json(_versionFourteen.Replace("'version':14,", "'version':14,'legacyLevel':8,"));
            var format = new TestGameControlSettingsFormat();

            var loaded = ControlSettings.FromJson(json, format, out var problems);

            Assert.That(problems, Is.Empty);
            Assert.That(loaded.Game, Is.EqualTo(new TestGameControlSettings(8)));
            Assert.That(format.LastVersion, Is.EqualTo(14));
            Assert.That(format.LastPath, Is.Empty);
        }

        [Test]
        public void VersionFourteenSavedAgainIsWrittenInTheCurrentVersionWithTheSameValues()
        {
            var json = Json(_versionFourteen.Replace("'version':14,", "'version':14,'legacyLevel':8,"));
            var loaded = ControlSettings.FromJson(json, TestGameControlSettingsFormat.Instance, out _);

            var saved = loaded.ToJson();

            Assert.That(saved, Does.StartWith("{\"version\":17,"));
            Assert.That(saved, Does.EndWith(",\"game\":{\"level\":8}}"));
            Assert.That(saved, Does.Not.Contain("legacyLevel"));
            Assert.That(ControlSettings.FromJson(saved, TestGameControlSettingsFormat.Instance, out var problems), Is.EqualTo(loaded));
            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void TheGameKeysOfAnOldVersionAreReportedWithoutTheGameFormat()
        {
            var json = Json(_versionFourteen.Replace("'version':14,", "'version':14,'legacyLevel':8,"));

            ControlSettings.FromJson(json, out var problems);

            Assert.That(problems, Is.EqualTo(Problems("ignored unknown key 'legacyLevel'")));
        }

        [Test]
        public void AGameSectionInAnOldVersionIsAnUnknownKey()
        {
            var json = Json(_versionFourteen.Replace("'version':14,", "'version':14,'game':{'level':1},"));

            var loaded = ControlSettings.FromJson(json, TestGameControlSettingsFormat.Instance, out var problems);

            Assert.That(problems, Is.EqualTo(Problems("ignored unknown key 'game'", "missing 'legacyLevel'")));
            Assert.That(loaded.Game, Is.EqualTo(TestGameControlSettingsFormat.Instance.Defaults));
        }

        [Test]
        public void ReadsVersionOneWithDefaultValuesAndNoProblems()
        {
            var loaded = ControlSettings.FromJson(Json("{'version':1}"), out var problems);

            Assert.That(problems, Is.Empty);
            Assert.That(loaded, Is.EqualTo(ControlSettings.Default));
        }

        [Test]
        public void ReadsHandWrittenVersionTwoWithWhitespace()
        {
            var json = Json(
                "{ 'version' : 2 ,\n  'mouseSensitivity': 150, 'gamepadSensitivity': 80,\n" +
                "  'fieldOfView': 75, 'masterVolume': 40, 'effectsVolume': 0 }");

            var loaded = ControlSettings.FromJson(json, out var problems);

            Assert.That(problems, Is.Empty);
            Assert.That(loaded.Get(ControlValue.MouseSensitivity), Is.EqualTo(150));
            Assert.That(loaded.Get(ControlValue.GamepadSensitivity), Is.EqualTo(80));
            Assert.That(loaded.FieldOfView, Is.EqualTo(75f));
            Assert.That(loaded.Get(ControlValue.CameraShakeIntensity), Is.EqualTo(100), "written from version 7");
        }

        // 音量は VolumeSettings だけが持つので、古い保存にある音量は読まずに捨て、知らないキーとしても知らせない。
        [Test]
        public void TheVolumesOfAnOldSaveAreSkippedWithoutProblems()
        {
            var json = Json(WithRootEntry(",'masterVolume':30,'effectsVolume':0,'musicVolume':70"));

            var loaded = ControlSettings.FromJson(json, out var problems);

            Assert.That(problems, Is.Empty);
            Assert.That(loaded, Is.EqualTo(ControlSettings.Default));
            Assert.That(loaded.ToJson(), Does.Not.Contain("Volume"));
        }

        [TestCase(6)]
        [TestCase(7)]
        public void VersionsSixAndSevenSkipTheirLanguageWithoutProblems(int version)
        {
            var json = Json(
                "{'version':" + version.ToString(System.Globalization.CultureInfo.InvariantCulture) +
                ",'mouseSensitivity':100,'gamepadSensitivity':100,'fieldOfView':60,'masterVolume':100,'effectsVolume':100," +
                (version >= 7 ? "'cameraShake':100," : string.Empty) +
                "'showNetStats':false,'colorPalette':'standard','showSubtitles':true,'language':'ja'}");

            var loaded = ControlSettings.FromJson(json, out var problems);

            Assert.That(problems, Is.Empty);
            Assert.That(loaded, Is.EqualTo(ControlSettings.Default.WithShowSubtitles(true)));
        }

        [Test]
        public void TheCurrentVersionReportsALanguageAsUnknown()
        {
            var json = Json(WithRootEntry(",'language':'ja'"));

            ControlSettings.FromJson(json, out var problems);

            Assert.That(problems, Is.EqualTo(Problems("ignored unknown key 'language'")));
        }

        [TestCase(2, "showNetStats")]
        [TestCase(3, "colorPalette")]
        [TestCase(4, "showSubtitles")]
        [TestCase(9, "invertLookY")]
        [TestCase(10, "quickMatchRegion")]
        [TestCase(11, "gyro")]
        [TestCase(12, "uiScale")]
        [TestCase(13, "musicVolume")]
        [TestCase(14, "game")]
        [TestCase(15, "accessibility")]
        public void AKeyFromALaterVersionIsUnknownInAnEarlierOne(int version, string key)
        {
            var json = Json("{'version':" + version.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",'" + key + "':true}");

            ControlSettings.FromJson(json, out var problems);

            Assert.That(problems, Has.Member("ignored unknown key '" + key + "'"));
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("{")]
        [TestCase("{'version':15,}")]
        [TestCase("{'version':15}{}")]
        [TestCase("[]")]
        [TestCase("null")]
        [TestCase("{}")]
        [TestCase("{'version':'15'}")]
        [TestCase("{'version':0}")]
        [TestCase("{'version':18}")]
        [TestCase("{'version':-1}")]
        public void BrokenDataFallsBackToAllDefaults(string text)
        {
            var loaded = ControlSettings.FromJson(Json(text), out var problems);

            Assert.That(loaded, Is.SameAs(ControlSettings.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
        }

        [Test]
        public void BrokenDataFallsBackToTheGameDefaultsWithTheGameFormat()
        {
            var loaded = ControlSettings.FromJson("{", TestGameControlSettingsFormat.Instance, out _);

            Assert.That(loaded, Is.EqualTo(ControlSettings.Default.WithGame(TestGameControlSettingsFormat.Instance.Defaults)));
        }

        [Test]
        public void ReportsTheVersionItRejected()
        {
            ControlSettings.FromJson(Json("{'version':18}"), out var problems);

            Assert.That(problems, Is.EqualTo(Problems("unsupported version 18 (expected 1 to 17)")));
        }

        [TestCase("'fieldOfView':60", "'fieldOfView':'75'", "'fieldOfView' must be an integer but was \"75\"")]
        [TestCase("'fieldOfView':60,", "", "missing 'fieldOfView'")]
        [TestCase("'showSubtitles':false", "'showSubtitles':1", "'showSubtitles' must be true or false but was 1")]
        [TestCase("'colorPalette':'standard'", "'colorPalette':'purple'", "'colorPalette' must be \"standard\", \"redGreen\" or \"blueYellow\" but was \"purple\"")]
        [TestCase("'quickMatchRegion':'auto'", "'quickMatchRegion':'North America'", "'quickMatchRegion' must be a region name (1 to 32 of a-z, 0-9 and '-', not starting or ending with '-') but was \"North America\"")]
        [TestCase("'gyroSensitivity':100", "'gyroSensitivity':null", "'gyroSensitivity' must be an integer but was null")]
        public void ABrokenEntryFallsBackOnlyForThatEntry(string from, string to, string reported)
        {
            var json = Json(_defaults.Replace("'uiScale':100", "'uiScale':90").Replace(from, to));

            var loaded = ControlSettings.FromJson(json, out var problems);

            Assert.That(problems, Is.EqualTo(Problems(reported)));
            Assert.That(loaded, Is.EqualTo(ControlSettings.Default.WithUiScale(90)));
        }

        [TestCase("'fieldOfView':60", "'fieldOfView':120", ControlValue.FieldOfView, 90)]
        [TestCase("'cameraShake':100", "'cameraShake':-5", ControlValue.CameraShakeIntensity, 0)]
        [TestCase("'uiScale':100", "'uiScale':10", ControlValue.UiScale, 80)]
        [TestCase("'mouseSensitivity':100", "'mouseSensitivity':99999999999", ControlValue.MouseSensitivity, 500)]
        public void AValueOutsideTheRangeIsClampedAndReported(string from, string to, ControlValue value, int expected)
        {
            var loaded = ControlSettings.FromJson(Json(_defaults.Replace(from, to)), out var problems);

            Assert.That(loaded.Get(value), Is.EqualTo(expected));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("is outside").And.Contain("using " + expected.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        [Test]
        public void AGyroSensitivityOutsideTheRangeIsClampedAndReported()
        {
            var loaded = ControlSettings.FromJson(Json(_defaults.Replace("'gyroSensitivity':100", "'gyroSensitivity':9000")), out var problems);

            Assert.That(loaded.GyroSensitivityPercent, Is.EqualTo(500));
            Assert.That(problems, Is.EqualTo(Problems("'gyroSensitivity' 9000 is outside 10 to 500; using 500")));
        }

        [Test]
        public void AFractionalValueBreaksTheWholeDocument()
        {
            var loaded = ControlSettings.FromJson(Json(_defaults.Replace("'fieldOfView':60", "'fieldOfView':60.5")), out var problems);

            Assert.That(loaded, Is.SameAs(ControlSettings.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith("not valid JSON"));
        }

        [Test]
        public void RejectsDeepNestingWithoutThrowing()
        {
            var json = new string('[', 200) + new string(']', 200);

            var loaded = ControlSettings.FromJson(json, out var problems);

            Assert.That(loaded, Is.SameAs(ControlSettings.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
        }

        [Test]
        public void RejectsNullInput()
        {
            Assert.Throws<ArgumentNullException>(() => ControlSettings.FromJson(null, out _));
            Assert.Throws<ArgumentNullException>(() => ControlSettings.FromJson(null, TestGameControlSettingsFormat.Instance, out _));
        }

        [Test]
        public void EqualityAndHashIncludeEveryEntryAndTheGameValues()
        {
            var game = ControlSettings.Default.WithGame(new TestGameControlSettings(3));

            Assert.That(ControlSettings.Default.With(ControlValue.UiScale, 90), Is.Not.EqualTo(ControlSettings.Default));
            Assert.That(ControlSettings.Default.WithTelemetryConsent(true), Is.Not.EqualTo(ControlSettings.Default));
            Assert.That(ControlSettings.Default.WithInvertGyroY(true), Is.Not.EqualTo(ControlSettings.Default));
            Assert.That(game, Is.Not.EqualTo(ControlSettings.Default));
            Assert.That(game, Is.Not.EqualTo(ControlSettings.Default.WithGame(new TestGameControlSettings(4))));
            Assert.That(game, Is.EqualTo(ControlSettings.Default.WithGame(new TestGameControlSettings(3))));
            Assert.That(game.GetHashCode(), Is.EqualTo(ControlSettings.Default.WithGame(new TestGameControlSettings(3)).GetHashCode()));
            Assert.That(game.WithGame(new TestGameControlSettings(3)), Is.SameAs(game));
            Assert.That(ControlSettings.Default, Is.Not.EqualTo(null));
        }

        [Test]
        public void ChangingACommonValueKeepsTheGameValues()
        {
            var game = new TestGameControlSettings(3);

            var changed = ControlSettings.Default.WithGame(game)
                .With(ControlValue.MouseSensitivity, 200)
                .WithPalette(ColorPalette.RedGreen)
                .WithGyroEnabled(true)
                .WithQuickMatchRegion("asia");

            Assert.That(changed.Game, Is.SameAs(game));
        }

        [TestCase(2.5f, false, 2.5f)]
        [TestCase(2.5f, true, -2.5f)]
        [TestCase(-0.75f, true, 0.75f)]
        public void ApplyInvertLookYFlipsTheVerticalLookOnlyWhenOn(float lookUp, bool invert, float expected)
        {
            Assert.That(ControlSettings.Default.WithInvertLookY(invert).ApplyInvertLookY(lookUp), Is.EqualTo(expected));
        }

        [TestCase(1.5f, true, false, 1.5f)]
        [TestCase(1.5f, false, true, -1.5f)]
        [TestCase(1.5f, true, true, -1.5f)]
        public void InvertGyroYIsSeparateFromInvertLookY(float lookUp, bool invertLookY, bool invertGyroY, float expected)
        {
            var settings = ControlSettings.Default.WithInvertLookY(invertLookY).WithInvertGyroY(invertGyroY);

            Assert.That(settings.ApplyInvertGyroY(lookUp), Is.EqualTo(expected));
        }

        [Test]
        public void TheGyroEntriesChangeOneByOne()
        {
            var on = ControlSettings.Default.WithGyroEnabled(true);
            var sensitive = on.WithGyroSensitivity(250);
            var inverted = sensitive.WithInvertGyroY(true);

            Assert.That(on.GyroEnabled, Is.True);
            Assert.That(on.GyroSensitivityPercent, Is.EqualTo(100));
            Assert.That(sensitive.GyroSensitivity, Is.EqualTo(2.5f));
            Assert.That(sensitive.GyroEnabled, Is.True);
            Assert.That(inverted.InvertGyroY, Is.True);
            Assert.That(inverted.GyroSensitivityPercent, Is.EqualTo(250));
            Assert.That(ControlSettings.GyroSensitivityRange.Min, Is.EqualTo(10));
            Assert.That(ControlSettings.GyroSensitivityRange.Max, Is.EqualTo(500));
            Assert.Throws<ArgumentOutOfRangeException>(() => ControlSettings.Default.WithGyroSensitivity(9));
            Assert.Throws<ArgumentOutOfRangeException>(() => ControlSettings.Default.WithGyroSensitivity(501));
        }

        [TestCase("auto", true)]
        [TestCase("asia", true)]
        [TestCase("eu-west-2", true)]
        [TestCase("", false)]
        [TestCase("-asia", false)]
        [TestCase("Asia", false)]
        [TestCase("north america", false)]
        public void RegionNamesAreLowercaseLettersDigitsAndInnerHyphens(string region, bool expected)
        {
            Assert.That(ControlSettings.IsValidRegion(region), Is.EqualTo(expected));
        }

        [Test]
        public void WithQuickMatchRegionRejectsWhatIsNotARegionName()
        {
            Assert.Throws<ArgumentNullException>(() => ControlSettings.Default.WithQuickMatchRegion(null));
            Assert.Throws<ArgumentException>(() => ControlSettings.Default.WithQuickMatchRegion("North America"));
            Assert.That(ControlSettings.Default.WithQuickMatchRegion("asia").PrefersAnyRegion, Is.False);
            Assert.That(ControlSettings.AutoRegion, Is.EqualTo(ServerRegion.Auto));
            Assert.That(ControlSettings.MaxRegionLength, Is.EqualTo(ServerRegion.MaxLength));
        }

        [Test]
        public void TheFieldHelpersReportLikeControlSettings()
        {
            var fields = new Dictionary<string, object>
            {
                ["flag"] = 1L,
                ["amount"] = 700L,
                ["mode"] = "Toggle",
            };
            var problems = new List<string>();
            var range = new ControlValueRange(0, 100, 50);

            Assert.That(ControlSettingsJson.ReadFlag(fields, "flag", "p.", true, problems), Is.True);
            Assert.That(ControlSettingsJson.ReadAmount(fields, "amount", "p.", range, 50, problems), Is.EqualTo(100));
            Assert.That(ControlSettingsJson.ReadHoldMode(fields, "mode", "p.", HoldMode.Hold, problems), Is.EqualTo(HoldMode.Hold));
            Assert.That(ControlSettingsJson.ReadFlag(fields, "gone", "p.", false, problems), Is.False);
            Assert.That(
                problems,
                Is.EqualTo(Problems(
                    "'p.flag' must be true or false but was 1",
                    "'p.amount' 700 is outside 0 to 100; using 100",
                    "'p.mode' must be \"hold\" or \"toggle\" but was \"Toggle\"",
                    "missing 'p.gone'")));
        }

        [Test]
        public void HoldModesKeepTheirSavedNames()
        {
            Assert.That(ControlSettingsJson.HoldModeName(HoldMode.Hold), Is.EqualTo("hold"));
            Assert.That(ControlSettingsJson.HoldModeName(HoldMode.Toggle), Is.EqualTo("toggle"));
            Assert.That(ControlSettingsJson.TryParseHoldMode("toggle", out var mode), Is.True);
            Assert.That(mode, Is.EqualTo(HoldMode.Toggle));
            Assert.That(ControlSettingsJson.TryParseHoldMode("Hold", out _), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => ControlSettingsJson.HoldModeName((HoldMode)99));
        }

        [TestCase(ColorVisionMode.None, "none")]
        [TestCase(ColorVisionMode.Protan, "protan")]
        [TestCase(ColorVisionMode.Deutan, "deutan")]
        [TestCase(ColorVisionMode.Tritan, "tritan")]
        public void ColorVisionModesKeepTheirSavedNames(ColorVisionMode mode, string name)
        {
            Assert.That(ControlSettingsJson.ColorVisionModeName(mode), Is.EqualTo(name));
            Assert.That(ControlSettingsJson.TryParseColorVisionMode(name, out var parsed), Is.True);
            Assert.That(parsed, Is.EqualTo(mode));
        }

        [Test]
        public void AColorVisionModeNameIsMatchedExactly()
        {
            Assert.That(ControlSettingsJson.TryParseColorVisionMode("Protan", out _), Is.False);
            Assert.That(ControlSettingsJson.TryParseColorVisionMode(string.Empty, out _), Is.False);
            Assert.That(ControlSettingsJson.TryParseColorVisionMode(null, out _), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => ControlSettingsJson.ColorVisionModeName((ColorVisionMode)99));
        }

        [Test]
        public void TheColorVisionHelperReportsLikeControlSettings()
        {
            var fields = new Dictionary<string, object>
            {
                ["good"] = "tritan",
                ["bad"] = "Tritan",
                ["number"] = 2L,
            };
            var problems = new List<string>();

            Assert.That(ControlSettingsJson.ReadColorVisionMode(fields, "good", "p.", ColorVisionMode.None, problems), Is.EqualTo(ColorVisionMode.Tritan));
            Assert.That(ControlSettingsJson.ReadColorVisionMode(fields, "bad", "p.", ColorVisionMode.Deutan, problems), Is.EqualTo(ColorVisionMode.Deutan));
            Assert.That(ControlSettingsJson.ReadColorVisionMode(fields, "number", "p.", ColorVisionMode.None, problems), Is.EqualTo(ColorVisionMode.None));
            Assert.That(ControlSettingsJson.ReadColorVisionMode(fields, "gone", "p.", ColorVisionMode.Protan, problems), Is.EqualTo(ColorVisionMode.Protan));
            Assert.That(
                problems,
                Is.EqualTo(Problems(
                    "'p.bad' must be \"none\", \"protan\", \"deutan\" or \"tritan\" but was \"Tritan\"",
                    "'p.number' must be \"none\", \"protan\", \"deutan\" or \"tritan\" but was 2",
                    "missing 'p.gone'")));
            Assert.Throws<ArgumentNullException>(() => ControlSettingsJson.ReadColorVisionMode(null, "good", "p.", ColorVisionMode.None, problems));
        }

        private static string Json(string text)
        {
            return text.Replace('\'', '"');
        }

        private static string WithRootEntry(string entry)
        {
            return _defaults.Insert(_defaults.Length - 1, entry);
        }

        // 定数配列を直接渡すと CA1861 になるので params で受ける
        private static string[] Problems(params string[] problems)
        {
            return problems;
        }
    }
}

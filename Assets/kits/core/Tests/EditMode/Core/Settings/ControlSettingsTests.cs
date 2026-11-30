using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class ControlSettingsTests
    {
        private const string _defaults =
            "{'version':17,'mouseSensitivity':100,'gamepadSensitivity':100,'fieldOfView':60,'masterVolume':100,'effectsVolume':100," +
            "'cameraShake':100,'stickDeadzone':125,'rumbleStrength':100,'uiScale':100,'musicVolume':100," +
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
        public void DefaultsKeepTheViewAndTheSoundAsTheyWereBeforeSettings()
        {
            var settings = ControlSettings.Default;

            Assert.That(settings.LookSensitivity(InputDeviceKind.KeyboardMouse), Is.EqualTo(1f));
            Assert.That(settings.LookSensitivity(InputDeviceKind.Gamepad), Is.EqualTo(1f));
            Assert.That(settings.FieldOfView, Is.EqualTo(60f));
            Assert.That(settings.MasterVolume, Is.EqualTo(1f));
            Assert.That(settings.EffectsVolume, Is.EqualTo(1f));
            Assert.That(settings.MusicVolume, Is.EqualTo(1f));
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
        [TestCase(ControlValue.MasterVolume, 0, 100, 100)]
        [TestCase(ControlValue.EffectsVolume, 0, 100, 100)]
        [TestCase(ControlValue.CameraShakeIntensity, 0, 100, 100)]
        [TestCase(ControlValue.StickDeadzone, 0, 500, 125)]
        [TestCase(ControlValue.RumbleStrength, 0, 100, 100)]
        [TestCase(ControlValue.UiScale, 80, 150, 100)]
        [TestCase(ControlValue.MusicVolume, 0, 100, 100)]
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
            Assert.That(ControlSettings.Default.With(ControlValue.MasterVolume, 100), Is.SameAs(ControlSettings.Default));
            Assert.That(ControlSettings.Default.WithShowSubtitles(false), Is.SameAs(ControlSettings.Default));
            Assert.That(ControlSettings.Default.WithGame(null), Is.SameAs(ControlSettings.Default));
        }

        [TestCase(ControlValue.MouseSensitivity, 9)]
        [TestCase(ControlValue.MouseSensitivity, 501)]
        [TestCase(ControlValue.FieldOfView, 59)]
        [TestCase(ControlValue.FieldOfView, 91)]
        [TestCase(ControlValue.MasterVolume, -1)]
        [TestCase(ControlValue.EffectsVolume, 101)]
        [TestCase(ControlValue.StickDeadzone, 501)]
        [TestCase(ControlValue.RumbleStrength, 101)]
        [TestCase(ControlValue.UiScale, 79)]
        [TestCase(ControlValue.MusicVolume, 101)]
        public void WithValueRejectsValuesOutsideTheRange(ControlValue value, int amount)
        {
            var thrown = Assert.Throws<ArgumentOutOfRangeException>(() => ControlSettings.Default.With(value, amount));

            Assert.That(thrown.Message, Does.Contain("must be between"));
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
                .With(ControlValue.MasterVolume, 0)
                .With(ControlValue.EffectsVolume, 55)
                .With(ControlValue.CameraShakeIntensity, 10)
                .WithStickDeadzone(300)
                .WithRumbleStrength(20)
                .WithUiScale(150)
                .WithMusicVolume(5)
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
            var json = ControlSettings.Default.WithMusicVolume(30).WithGame(new TestGameControlSettings(2)).ToJson();

            var loaded = ControlSettings.FromJson(json, out var problems);

            Assert.That(problems, Is.Empty);
            Assert.That(loaded, Is.EqualTo(ControlSettings.Default.WithMusicVolume(30)));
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
            Assert.That(loaded.MasterVolume, Is.EqualTo(0.4f));
            Assert.That(loaded.EffectsVolume, Is.Zero);
            Assert.That(loaded.MusicVolume, Is.EqualTo(0.7f));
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
            Assert.That(loaded.Get(ControlValue.MasterVolume), Is.EqualTo(40));
            Assert.That(loaded.Get(ControlValue.EffectsVolume), Is.Zero);
            Assert.That(loaded.Get(ControlValue.CameraShakeIntensity), Is.EqualTo(100), "written from version 7");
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
            var json = Json(_defaults.Replace("'musicVolume':100", "'musicVolume':30").Replace(from, to));

            var loaded = ControlSettings.FromJson(json, out var problems);

            Assert.That(problems, Is.EqualTo(Problems(reported)));
            Assert.That(loaded, Is.EqualTo(ControlSettings.Default.WithMusicVolume(30)));
        }

        [TestCase("'fieldOfView':60", "'fieldOfView':120", ControlValue.FieldOfView, 90)]
        [TestCase("'masterVolume':100", "'masterVolume':-5", ControlValue.MasterVolume, 0)]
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

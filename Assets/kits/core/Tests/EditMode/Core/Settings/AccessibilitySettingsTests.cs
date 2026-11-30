using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class AccessibilitySettingsTests
    {
        private const string _defaultSection =
            "{'subtitleSize':100,'subtitleBackground':60,'textScale':100,'reducedMotionScale':25,'reduceMotion':false,'holdModes':{}," +
            "'colorVision':'none'}";

        // 版 16 で書いたアクセシビリティの欄。色覚はまだ無い。
        private const string _versionSixteenSection =
            "{'subtitleSize':120,'subtitleBackground':60,'textScale':100,'reducedMotionScale':25,'reduceMotion':true,'holdModes':{'aim':'toggle'}}";

        // 版 15 で書いた保存。どの値も初期値から変えてあり、アクセシビリティの欄はまだ無い。
        private const string _versionFifteen =
            "{'version':15,'mouseSensitivity':150,'gamepadSensitivity':80,'fieldOfView':75,'masterVolume':40,'effectsVolume':0," +
            "'cameraShake':30,'stickDeadzone':200,'rumbleStrength':60,'uiScale':120,'musicVolume':70," +
            "'invertLookY':true,'rumble':false,'gyro':true,'gyroSensitivity':150,'invertGyroY':true," +
            "'showNetStats':true,'colorPalette':'redGreen','showSubtitles':true,'quickMatchRegion':'asia','telemetryConsent':true," +
            "'game':{'level':6}}";

        [Test]
        public void DefaultsKeepSubtitlesTextAndMotionAsTheyWere()
        {
            var settings = AccessibilitySettings.Default;

            Assert.That(settings.SubtitleScale, Is.EqualTo(1f));
            Assert.That(settings.SubtitleBackgroundOpacity, Is.EqualTo(0.6f));
            Assert.That(settings.TextScale, Is.EqualTo(1f));
            Assert.That(settings.ReduceMotion, Is.False);
            Assert.That(settings.ReducedMotionScale, Is.EqualTo(0.25f));
            Assert.That(settings.MotionScale, Is.EqualTo(1f));
            Assert.That(settings.HoldModes, Is.Empty);
            Assert.That(settings.ColorVision, Is.EqualTo(ColorVisionMode.None));
            Assert.That(ControlSettings.Default.Accessibility, Is.SameAs(settings));
        }

        [TestCase(AccessibilityValue.SubtitleSize, 75, 200, 100)]
        [TestCase(AccessibilityValue.SubtitleBackgroundOpacity, 0, 100, 60)]
        [TestCase(AccessibilityValue.TextScale, 100, 200, 100)]
        [TestCase(AccessibilityValue.ReducedMotionScale, 0, 100, 25)]
        public void ValueRangesAndDefaults(AccessibilityValue value, int min, int max, int expectedDefault)
        {
            var range = AccessibilitySettings.RangeOf(value);

            Assert.That(range.Min, Is.EqualTo(min));
            Assert.That(range.Max, Is.EqualTo(max));
            Assert.That(range.Default, Is.EqualTo(expectedDefault));
            Assert.That(AccessibilitySettings.Default.Get(value), Is.EqualTo(expectedDefault));
        }

        [Test]
        public void ListsEveryValueOnce()
        {
            // Unity の .NET には Enum.GetValues<TEnum>() が無いので、dotnet でだけ出る CA2263 を止める
#pragma warning disable CA2263
            Assert.That(AccessibilitySettings.Values, Is.EquivalentTo(Enum.GetValues(typeof(AccessibilityValue))));
#pragma warning restore CA2263
            Assert.That(AccessibilitySettings.Values, Is.Unique);
        }

        [Test]
        public void WithValueChangesOnlyThatValue()
        {
            var changed = AccessibilitySettings.Default.With(AccessibilityValue.SubtitleSize, 150);

            Assert.That(changed.SubtitleScale, Is.EqualTo(1.5f));
            foreach (var value in AccessibilitySettings.Values)
            {
                if (value != AccessibilityValue.SubtitleSize)
                {
                    Assert.That(changed.Get(value), Is.EqualTo(AccessibilitySettings.Default.Get(value)), value.ToString());
                }
            }

            Assert.That(AccessibilitySettings.Default.SubtitleScale, Is.EqualTo(1f), "the defaults are not changed");
            Assert.That(AccessibilitySettings.Default.With(AccessibilityValue.TextScale, 100), Is.SameAs(AccessibilitySettings.Default));
            Assert.That(AccessibilitySettings.Default.WithReduceMotion(false), Is.SameAs(AccessibilitySettings.Default));
        }

        [TestCase(AccessibilityValue.SubtitleSize, 74, "subtitleSize must be between 75 and 200")]
        [TestCase(AccessibilityValue.SubtitleSize, 201, "subtitleSize must be between 75 and 200")]
        [TestCase(AccessibilityValue.SubtitleBackgroundOpacity, -1, "subtitleBackground must be between 0 and 100")]
        [TestCase(AccessibilityValue.SubtitleBackgroundOpacity, 101, "subtitleBackground must be between 0 and 100")]
        [TestCase(AccessibilityValue.TextScale, 99, "textScale must be between 100 and 200")]
        [TestCase(AccessibilityValue.TextScale, 201, "textScale must be between 100 and 200")]
        [TestCase(AccessibilityValue.ReducedMotionScale, 101, "reducedMotionScale must be between 0 and 100")]
        public void WithValueRejectsValuesOutsideTheRange(AccessibilityValue value, int amount, string message)
        {
            var thrown = Assert.Throws<ArgumentOutOfRangeException>(() => AccessibilitySettings.Default.With(value, amount));

            Assert.That(thrown.Message, Does.Contain(message));
        }

        [Test]
        public void RejectsUnknownValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => AccessibilitySettings.Default.With((AccessibilityValue)99, 100));
            Assert.Throws<ArgumentOutOfRangeException>(() => AccessibilitySettings.Default.Get((AccessibilityValue)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => AccessibilitySettings.RangeOf((AccessibilityValue)99));
        }

        [TestCase(false, 25, 1f)]
        [TestCase(true, 25, 0.25f)]
        [TestCase(true, 0, 0f)]
        [TestCase(true, 100, 1f)]
        [TestCase(false, 0, 1f)]
        public void ReduceMotionScalesMotionOnlyWhenOn(bool reduce, int reducedScale, float expected)
        {
            var settings = AccessibilitySettings.Default
                .WithReduceMotion(reduce)
                .With(AccessibilityValue.ReducedMotionScale, reducedScale);

            Assert.That(settings.MotionScale, Is.EqualTo(expected));
            Assert.That(settings.ApplyMotion(2f), Is.EqualTo(2f * expected));
        }

        [Test]
        public void ReduceMotionWeakensTheCameraShakeWithoutChangingTheChosenIntensity()
        {
            var settings = ControlSettings.Default
                .With(ControlValue.CameraShakeIntensity, 80)
                .WithAccessibility(AccessibilitySettings.Default.WithReduceMotion(true).With(AccessibilityValue.ReducedMotionScale, 50));

            Assert.That(settings.CameraShakeIntensity, Is.EqualTo(0.8f));
            Assert.That(settings.EffectiveCameraShakeIntensity, Is.EqualTo(0.4f).Within(1e-6f));
            Assert.That(
                settings.WithAccessibility(settings.Accessibility.WithReduceMotion(false)).EffectiveCameraShakeIntensity,
                Is.EqualTo(0.8f));
            Assert.That(ControlSettings.Default.EffectiveCameraShakeIntensity, Is.EqualTo(1f));
        }

        [Test]
        public void AnActionWithoutASavedModeUsesTheGivenFallback()
        {
            var settings = AccessibilitySettings.Default;

            Assert.That(settings.HoldModeOf("crouch"), Is.EqualTo(HoldMode.Hold));
            Assert.That(settings.HoldModeOf("crouch", HoldMode.Toggle), Is.EqualTo(HoldMode.Toggle));
            Assert.That(AccessibilitySettings.DefaultHoldMode, Is.EqualTo(HoldMode.Hold));
        }

        [Test]
        public void ASavedModeWinsOverTheFallbackPerAction()
        {
            var settings = AccessibilitySettings.Default
                .WithHoldMode("crouch", HoldMode.Toggle)
                .WithHoldMode("sprint", HoldMode.Hold);

            Assert.That(settings.HoldModeOf("crouch", HoldMode.Hold), Is.EqualTo(HoldMode.Toggle));
            Assert.That(settings.HoldModeOf("sprint", HoldMode.Toggle), Is.EqualTo(HoldMode.Hold));
            Assert.That(settings.HoldModeOf("aim", HoldMode.Toggle), Is.EqualTo(HoldMode.Toggle));
            Assert.That(settings.HoldModes, Has.Count.EqualTo(2));
            Assert.That(AccessibilitySettings.Default.HoldModes, Is.Empty, "the defaults are not changed");
        }

        [Test]
        public void WithoutHoldModeGoesBackToTheFallback()
        {
            var toggled = AccessibilitySettings.Default.WithHoldMode("crouch", HoldMode.Toggle);

            var cleared = toggled.WithoutHoldMode("crouch");

            Assert.That(cleared.HoldModeOf("crouch", HoldMode.Hold), Is.EqualTo(HoldMode.Hold));
            Assert.That(cleared, Is.EqualTo(AccessibilitySettings.Default));
            Assert.That(cleared.WithoutHoldMode("crouch"), Is.SameAs(cleared));
            Assert.That(toggled.WithHoldMode("crouch", HoldMode.Toggle), Is.SameAs(toggled));
        }

        [TestCase("")]
        [TestCase("hold to aim")]
        [TestCase("aim\t")]
        [TestCase("aim\n")]
        public void RejectsWhatIsNotAnActionKey(string action)
        {
            Assert.That(AccessibilitySettings.IsValidAction(action), Is.False);
            Assert.Throws<ArgumentException>(() => AccessibilitySettings.Default.WithHoldMode(action, HoldMode.Toggle));
            Assert.Throws<ArgumentException>(() => AccessibilitySettings.Default.HoldModeOf(action));
            Assert.Throws<ArgumentException>(() => AccessibilitySettings.Default.WithoutHoldMode(action));
        }

        [Test]
        public void ActionKeysAreUpToTheMaxLength()
        {
            Assert.That(AccessibilitySettings.IsValidAction("menu.confirm"), Is.True);
            Assert.That(AccessibilitySettings.IsValidAction(new string('a', AccessibilitySettings.MaxActionLength)), Is.True);
            Assert.That(AccessibilitySettings.IsValidAction(new string('a', AccessibilitySettings.MaxActionLength + 1)), Is.False);
            Assert.That(AccessibilitySettings.IsValidAction(null), Is.False);
            Assert.Throws<ArgumentNullException>(() => AccessibilitySettings.Default.WithHoldMode(null, HoldMode.Toggle));
            Assert.Throws<ArgumentNullException>(() => AccessibilitySettings.Default.HoldModeOf(null));
        }

        [Test]
        public void RejectsUnknownHoldModes()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => AccessibilitySettings.Default.WithHoldMode("aim", (HoldMode)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => AccessibilitySettings.Default.HoldModeOf("aim", (HoldMode)99));
        }

        [Test]
        public void KeepsAtMostTheMaxNumberOfActions()
        {
            var settings = AccessibilitySettings.Default;
            for (var i = 0; i < AccessibilitySettings.MaxHoldActions; i++)
            {
                settings = settings.WithHoldMode("action" + i.ToString(CultureInfo.InvariantCulture), HoldMode.Toggle);
            }

            Assert.That(settings.HoldModes, Has.Count.EqualTo(64));
            Assert.Throws<InvalidOperationException>(() => settings.WithHoldMode("one-more", HoldMode.Toggle));
            Assert.That(settings.WithHoldMode("action0", HoldMode.Hold).HoldModeOf("action0"), Is.EqualTo(HoldMode.Hold));
        }

        [Test]
        public void CreatesAHoldToggleStateThatWorksInTheSavedMode()
        {
            var settings = AccessibilitySettings.Default.WithHoldMode("crouch", HoldMode.Toggle);

            var crouch = settings.CreateHoldToggleState("crouch", HoldMode.Hold);
            var sprint = settings.CreateHoldToggleState("sprint", HoldMode.Hold);

            Assert.That(crouch.Mode, Is.EqualTo(HoldMode.Toggle));
            Assert.That(crouch.Update(true, true), Is.True);
            Assert.That(crouch.Update(false, false), Is.True, "a toggle stays on after release");
            Assert.That(sprint.Mode, Is.EqualTo(HoldMode.Hold));
            Assert.That(sprint.Update(true, true), Is.True);
            Assert.That(sprint.Update(false, false), Is.False, "a hold ends on release");
        }

        [Test]
        public void ApplyHoldModeSwitchesAnExistingStateAndReleasesIt()
        {
            var state = new HoldToggleState(HoldMode.Toggle);
            state.Update(true, true);

            AccessibilitySettings.Default.WithHoldMode("aim", HoldMode.Hold).ApplyHoldMode(state, "aim", HoldMode.Toggle);

            Assert.That(state.Mode, Is.EqualTo(HoldMode.Hold));
            Assert.That(state.IsActive, Is.False);
            Assert.Throws<ArgumentNullException>(() => AccessibilitySettings.Default.ApplyHoldMode(null, "aim", HoldMode.Hold));
        }

        [Test]
        public void WritesInAFixedFormatWithTheActionsInKeyOrder()
        {
            var settings = AccessibilitySettings.Default
                .WithHoldMode("sprint", HoldMode.Toggle)
                .WithHoldMode("aim", HoldMode.Hold)
                .WithHoldMode("Zoom", HoldMode.Toggle);

            Assert.That(AccessibilitySettings.Default.ToJson(), Is.EqualTo(Json(_defaultSection)));
            Assert.That(
                settings.ToJson(),
                Is.EqualTo(Json(
                    "{'subtitleSize':100,'subtitleBackground':60,'textScale':100,'reducedMotionScale':25,'reduceMotion':false," +
                    "'holdModes':{'Zoom':'toggle','aim':'hold','sprint':'toggle'},'colorVision':'none'}")));
            Assert.That(settings.ToString(), Is.EqualTo(settings.ToJson()));
            Assert.Throws<ArgumentNullException>(() => settings.WriteJson(null));
        }

        [Test]
        public void ControlSettingsWriteTheSectionUnderAccessibilityBeforeTheGame()
        {
            var settings = ControlSettings.Default
                .WithAccessibility(AccessibilitySettings.Default.WithReduceMotion(true))
                .WithGame(new TestGameControlSettings(3));

            var json = settings.ToJson();

            Assert.That(
                json,
                Does.EndWith(Json(
                    ",'accessibility':{'subtitleSize':100,'subtitleBackground':60,'textScale':100,'reducedMotionScale':25," +
                    "'reduceMotion':true,'holdModes':{},'colorVision':'none'},'game':{'level':3}}")));
        }

        [Test]
        public void RoundTripsEveryEntryThroughControlSettings()
        {
            var accessibility = AccessibilitySettings.Default
                .With(AccessibilityValue.SubtitleSize, 180)
                .With(AccessibilityValue.SubtitleBackgroundOpacity, 0)
                .With(AccessibilityValue.TextScale, 140)
                .With(AccessibilityValue.ReducedMotionScale, 10)
                .WithReduceMotion(true)
                .WithHoldMode("crouch", HoldMode.Toggle)
                .WithHoldMode("aim", HoldMode.Hold)
                .WithColorVision(ColorVisionMode.Deutan);
            var settings = ControlSettings.Default.WithUiScale(90).WithAccessibility(accessibility);

            var loaded = ControlSettings.FromJson(settings.ToJson(), out var problems);

            Assert.That(problems, Is.Empty);
            Assert.That(loaded, Is.EqualTo(settings));
            Assert.That(loaded.GetHashCode(), Is.EqualTo(settings.GetHashCode()));
            Assert.That(loaded.Accessibility.SubtitleScale, Is.EqualTo(1.8f));
            Assert.That(loaded.Accessibility.SubtitleBackgroundOpacity, Is.Zero);
            Assert.That(loaded.Accessibility.TextScale, Is.EqualTo(1.4f));
            Assert.That(loaded.Accessibility.MotionScale, Is.EqualTo(0.1f));
            Assert.That(loaded.Accessibility.HoldModeOf("crouch"), Is.EqualTo(HoldMode.Toggle));
            Assert.That(loaded.Accessibility.ColorVision, Is.EqualTo(ColorVisionMode.Deutan));
        }

        [Test]
        public void VersionFifteenReadsTheAccessibilityDefaultsAndKeepsEveryOtherValue()
        {
            var loaded = ControlSettings.FromJson(Json(_versionFifteen), TestGameControlSettingsFormat.Instance, out var problems);

            Assert.That(problems, Is.Empty);
            Assert.That(loaded.Accessibility, Is.EqualTo(AccessibilitySettings.Default));
            Assert.That(loaded.LookSensitivity(InputDeviceKind.KeyboardMouse), Is.EqualTo(1.5f));
            Assert.That(loaded.LookSensitivity(InputDeviceKind.Gamepad), Is.EqualTo(0.8f));
            Assert.That(loaded.FieldOfView, Is.EqualTo(75f));
            Assert.That(loaded.MasterVolume, Is.EqualTo(0.4f));
            Assert.That(loaded.EffectsVolume, Is.Zero);
            Assert.That(loaded.MusicVolume, Is.EqualTo(0.7f));
            Assert.That(loaded.CameraShakeIntensity, Is.EqualTo(0.3f));
            Assert.That(loaded.EffectiveCameraShakeIntensity, Is.EqualTo(0.3f));
            Assert.That(loaded.StickDeadzone, Is.EqualTo(0.2f));
            Assert.That(loaded.RumbleStrength, Is.EqualTo(0.6f));
            Assert.That(loaded.UiScale, Is.EqualTo(1.2f));
            Assert.That(loaded.InvertLookY, Is.True);
            Assert.That(loaded.RumbleEnabled, Is.False);
            Assert.That(loaded.GyroEnabled, Is.True);
            Assert.That(loaded.GyroSensitivityPercent, Is.EqualTo(150));
            Assert.That(loaded.InvertGyroY, Is.True);
            Assert.That(loaded.ShowNetStats, Is.True);
            Assert.That(loaded.Palette, Is.EqualTo(ColorPalette.RedGreen));
            Assert.That(loaded.ShowSubtitles, Is.True);
            Assert.That(loaded.QuickMatchRegion, Is.EqualTo("asia"));
            Assert.That(loaded.TelemetryConsent, Is.True);
            Assert.That(loaded.Game, Is.EqualTo(new TestGameControlSettings(6)));
        }

        [Test]
        public void VersionFifteenSavedAgainIsWrittenInTheCurrentVersionWithTheSameValues()
        {
            var loaded = ControlSettings.FromJson(Json(_versionFifteen), TestGameControlSettingsFormat.Instance, out _);

            var saved = loaded.ToJson();

            Assert.That(saved, Does.StartWith("{\"version\":17,"));
            Assert.That(saved, Does.Contain(Json("'accessibility':" + _defaultSection + ",'game':{'level':6}}")));
            Assert.That(ControlSettings.FromJson(saved, TestGameControlSettingsFormat.Instance, out var problems), Is.EqualTo(loaded));
            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void AMissingSectionInTheCurrentVersionGivesTheDefaults()
        {
            var json = Json(_versionFifteen.Replace("'version':15", "'version':17").Replace(",'game':{'level':6}", string.Empty));

            var loaded = ControlSettings.FromJson(json, out var problems);

            Assert.That(problems, Is.EqualTo(Problems("missing 'accessibility'")));
            Assert.That(loaded.Accessibility, Is.SameAs(AccessibilitySettings.Default));
            Assert.That(loaded.FieldOfView, Is.EqualTo(75f));
        }

        [TestCase("true", "true")]
        [TestCase("[]", "an array")]
        [TestCase("'large'", "\"large\"")]
        public void ASectionThatIsNotAnObjectGivesTheDefaults(string section, string described)
        {
            var loaded = ControlSettings.FromJson(WithSection(section), out var problems);

            Assert.That(problems, Is.EqualTo(Problems("'accessibility' must be an object but was " + described)));
            Assert.That(loaded.Accessibility, Is.SameAs(AccessibilitySettings.Default));
        }

        [TestCase("'subtitleSize':100", "'subtitleSize':'big'", "'accessibility.subtitleSize' must be an integer but was \"big\"")]
        [TestCase("'textScale':100,", "", "missing 'accessibility.textScale'")]
        [TestCase("'reduceMotion':false", "'reduceMotion':0", "'accessibility.reduceMotion' must be true or false but was 0")]
        [TestCase(",'holdModes':{}", "", "missing 'accessibility.holdModes'")]
        [TestCase("'holdModes':{}", "'holdModes':['aim']", "'accessibility.holdModes' must be an object but was an array")]
        [TestCase("{'subtitleSize'", "{'speed':2,'subtitleSize'", "ignored unknown key 'accessibility.speed'")]
        public void ABrokenEntryFallsBackOnlyForThatEntry(string from, string to, string reported)
        {
            var section = _defaultSection.Replace("'subtitleBackground':60", "'subtitleBackground':20").Replace(from, to);

            var loaded = ControlSettings.FromJson(WithSection(section), out var problems);

            Assert.That(problems, Is.EqualTo(Problems(reported)));
            Assert.That(
                loaded.Accessibility,
                Is.EqualTo(AccessibilitySettings.Default.With(AccessibilityValue.SubtitleBackgroundOpacity, 20)));
        }

        [TestCase("'subtitleSize':100", "'subtitleSize':500", AccessibilityValue.SubtitleSize, 200)]
        [TestCase("'textScale':100", "'textScale':50", AccessibilityValue.TextScale, 100)]
        [TestCase("'subtitleBackground':60", "'subtitleBackground':-3", AccessibilityValue.SubtitleBackgroundOpacity, 0)]
        public void AValueOutsideTheRangeIsClampedAndReported(string from, string to, AccessibilityValue value, int expected)
        {
            var loaded = ControlSettings.FromJson(WithSection(_defaultSection.Replace(from, to)), out var problems);

            Assert.That(loaded.Accessibility.Get(value), Is.EqualTo(expected));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith("'accessibility.").And.Contain("using " + expected.ToString(CultureInfo.InvariantCulture)));
        }

        [Test]
        public void ABrokenHoldModeSkipsOnlyThatAction()
        {
            var section = _defaultSection.Replace(
                "'holdModes':{}",
                "'holdModes':{'crouch':'toggle','aim':'Toggle','sprint':1,'hold to aim':'toggle'}");

            var loaded = ControlSettings.FromJson(WithSection(section), out var problems);

            Assert.That(
                problems,
                Is.EqualTo(Problems(
                    "'accessibility.holdModes.aim' must be \"hold\" or \"toggle\" but was \"Toggle\"",
                    "'accessibility.holdModes.sprint' must be \"hold\" or \"toggle\" but was 1",
                    "ignored 'accessibility.holdModes.hold to aim': an action must be 1 to 64 characters without spaces or control characters")));
            Assert.That(loaded.Accessibility.HoldModes, Has.Count.EqualTo(1));
            Assert.That(loaded.Accessibility.HoldModeOf("crouch"), Is.EqualTo(HoldMode.Toggle));
            Assert.That(loaded.Accessibility.HoldModeOf("aim", HoldMode.Toggle), Is.EqualTo(HoldMode.Toggle));
        }

        [Test]
        public void ReadsAtMostTheMaxNumberOfActions()
        {
            var entries = new StringBuilder();
            for (var i = 0; i <= AccessibilitySettings.MaxHoldActions; i++)
            {
                entries.Append(i == 0 ? string.Empty : ",").Append("'action").Append(i.ToString(CultureInfo.InvariantCulture)).Append("':'toggle'");
            }

            var section = _defaultSection.Replace("'holdModes':{}", "'holdModes':{" + entries + "}");

            var loaded = ControlSettings.FromJson(WithSection(section), out var problems);

            Assert.That(loaded.Accessibility.HoldModes, Has.Count.EqualTo(64));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("at most 64 actions"));
        }

        [Test]
        public void ReadRejectsNullArguments()
        {
            var fields = new Dictionary<string, object>();
            var problems = new List<string>();

            Assert.Throws<ArgumentNullException>(() => AccessibilitySettings.Read(null, string.Empty, problems));
            Assert.Throws<ArgumentNullException>(() => AccessibilitySettings.Read(fields, null, problems));
            Assert.Throws<ArgumentNullException>(() => AccessibilitySettings.Read(fields, string.Empty, null));
            Assert.Throws<ArgumentNullException>(() => ControlSettings.Default.WithAccessibility(null));
        }

        [Test]
        public void EqualityAndHashIncludeEveryEntry()
        {
            var toggled = AccessibilitySettings.Default.WithHoldMode("aim", HoldMode.Toggle);

            Assert.That(AccessibilitySettings.Default.With(AccessibilityValue.TextScale, 120), Is.Not.EqualTo(AccessibilitySettings.Default));
            Assert.That(AccessibilitySettings.Default.WithReduceMotion(true), Is.Not.EqualTo(AccessibilitySettings.Default));
            Assert.That(AccessibilitySettings.Default.WithColorVision(ColorVisionMode.Protan), Is.Not.EqualTo(AccessibilitySettings.Default));
            Assert.That(
                AccessibilitySettings.Default.WithColorVision(ColorVisionMode.Protan),
                Is.Not.EqualTo(AccessibilitySettings.Default.WithColorVision(ColorVisionMode.Deutan)));
            Assert.That(
                AccessibilitySettings.Default.WithColorVision(ColorVisionMode.Tritan).GetHashCode(),
                Is.EqualTo(AccessibilitySettings.Default.WithColorVision(ColorVisionMode.Tritan).GetHashCode()));
            Assert.That(toggled, Is.Not.EqualTo(AccessibilitySettings.Default));
            Assert.That(toggled, Is.Not.EqualTo(AccessibilitySettings.Default.WithHoldMode("aim", HoldMode.Hold)));
            Assert.That(toggled, Is.Not.EqualTo(AccessibilitySettings.Default.WithHoldMode("crouch", HoldMode.Toggle)));
            Assert.That(toggled, Is.EqualTo(AccessibilitySettings.Default.WithHoldMode("aim", HoldMode.Toggle)));
            Assert.That(toggled.GetHashCode(), Is.EqualTo(AccessibilitySettings.Default.WithHoldMode("aim", HoldMode.Toggle).GetHashCode()));
            Assert.That(AccessibilitySettings.Default, Is.Not.EqualTo(null));
            Assert.That(ControlSettings.Default.WithAccessibility(toggled), Is.Not.EqualTo(ControlSettings.Default));
            Assert.That(ControlSettings.Default.WithAccessibility(AccessibilitySettings.Default), Is.SameAs(ControlSettings.Default));
        }

        [Test]
        public void ChangingACommonValueKeepsTheAccessibilityAndTheGameValues()
        {
            var accessibility = AccessibilitySettings.Default.WithReduceMotion(true);
            var game = new TestGameControlSettings(3);

            var changed = ControlSettings.Default
                .WithAccessibility(accessibility)
                .WithGame(game)
                .With(ControlValue.MouseSensitivity, 200)
                .WithShowSubtitles(true)
                .WithGyroEnabled(true)
                .WithQuickMatchRegion("asia");

            Assert.That(changed.Accessibility, Is.SameAs(accessibility));
            Assert.That(changed.Game, Is.SameAs(game));
            Assert.That(changed.WithAccessibility(AccessibilitySettings.Default).Game, Is.SameAs(game));
        }

        [Test]
        public void WithColorVisionChangesOnlyTheMode()
        {
            var settings = AccessibilitySettings.Default
                .WithReduceMotion(true)
                .WithHoldMode("aim", HoldMode.Toggle)
                .With(AccessibilityValue.TextScale, 150);

            var changed = settings.WithColorVision(ColorVisionMode.Tritan);

            Assert.That(changed.ColorVision, Is.EqualTo(ColorVisionMode.Tritan));
            Assert.That(changed.ReduceMotion, Is.True);
            Assert.That(changed.HoldModeOf("aim"), Is.EqualTo(HoldMode.Toggle));
            Assert.That(changed.TextScale, Is.EqualTo(1.5f));
            Assert.That(settings.ColorVision, Is.EqualTo(ColorVisionMode.None), "the original is not changed");
            Assert.That(changed.WithColorVision(ColorVisionMode.Tritan), Is.SameAs(changed));
            Assert.That(AccessibilitySettings.Default.WithColorVision(ColorVisionMode.None), Is.SameAs(AccessibilitySettings.Default));
            Assert.That(changed.WithReduceMotion(false).ColorVision, Is.EqualTo(ColorVisionMode.Tritan));
            Assert.That(changed.WithHoldMode("crouch", HoldMode.Toggle).ColorVision, Is.EqualTo(ColorVisionMode.Tritan));
            Assert.That(changed.WithoutHoldMode("aim").ColorVision, Is.EqualTo(ColorVisionMode.Tritan));
            Assert.That(changed.With(AccessibilityValue.TextScale, 100).ColorVision, Is.EqualTo(ColorVisionMode.Tritan));
        }

        [Test]
        public void RejectsUnknownColorVisionModes()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => AccessibilitySettings.Default.WithColorVision((ColorVisionMode)99));
        }

        // AccessibilityValue を並べる設定画面に、まだつないでいない色覚が出ないようにする。
        [Test]
        public void TheColorVisionModeIsNotAnAccessibilityValue()
        {
            // Unity の .NET には Enum.GetNames<TEnum>() が無いので、dotnet でだけ出る CA2263 を止める
#pragma warning disable CA2263
            Assert.That(Enum.GetNames(typeof(AccessibilityValue)), Has.None.Contains("Color"));
#pragma warning restore CA2263
        }

        [TestCase(ColorVisionMode.None, "none")]
        [TestCase(ColorVisionMode.Protan, "protan")]
        [TestCase(ColorVisionMode.Deutan, "deutan")]
        [TestCase(ColorVisionMode.Tritan, "tritan")]
        public void RoundTripsEachColorVisionModeByItsSavedName(ColorVisionMode mode, string name)
        {
            var settings = ControlSettings.Default.WithAccessibility(AccessibilitySettings.Default.WithColorVision(mode));

            var json = settings.ToJson();
            var loaded = ControlSettings.FromJson(json, out var problems);

            Assert.That(json, Does.EndWith(Json(",'holdModes':{},'colorVision':'" + name + "'}}")));
            Assert.That(problems, Is.Empty);
            Assert.That(loaded.Accessibility.ColorVision, Is.EqualTo(mode));
            Assert.That(loaded, Is.EqualTo(settings));
        }

        [Test]
        public void VersionSixteenReadsWithoutAColorVisionAndKeepsEveryOtherEntry()
        {
            var loaded = ControlSettings.FromJson(WithSection(_versionSixteenSection, 16), out var problems);

            Assert.That(problems, Is.Empty);
            Assert.That(loaded.Accessibility.ColorVision, Is.EqualTo(ColorVisionMode.None));
            Assert.That(
                loaded.Accessibility,
                Is.EqualTo(AccessibilitySettings.Default
                    .With(AccessibilityValue.SubtitleSize, 120)
                    .WithReduceMotion(true)
                    .WithHoldMode("aim", HoldMode.Toggle)));
        }

        [Test]
        public void VersionSixteenSavedAgainWritesTheColorVision()
        {
            var loaded = ControlSettings.FromJson(WithSection(_versionSixteenSection, 16), out _);

            var saved = loaded.ToJson();

            Assert.That(saved, Does.StartWith("{\"version\":17,"));
            Assert.That(saved, Does.EndWith(Json(",'holdModes':{'aim':'toggle'},'colorVision':'none'}}")));
            Assert.That(ControlSettings.FromJson(saved, out var problems), Is.EqualTo(loaded));
            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void AColorVisionInVersionSixteenIsAnUnknownKey()
        {
            var section = _versionSixteenSection.Replace("'reduceMotion':true", "'reduceMotion':true,'colorVision':'protan'");

            var loaded = ControlSettings.FromJson(WithSection(section, 16), out var problems);

            Assert.That(problems, Is.EqualTo(Problems("ignored unknown key 'accessibility.colorVision'")));
            Assert.That(loaded.Accessibility.ColorVision, Is.EqualTo(ColorVisionMode.None));
            Assert.That(loaded.Accessibility.ReduceMotion, Is.True);
        }

        [TestCase(",'colorVision':'none'", "", "missing 'accessibility.colorVision'")]
        [TestCase("'colorVision':'none'", "'colorVision':'Protan'", "'accessibility.colorVision' must be \"none\", \"protan\", \"deutan\" or \"tritan\" but was \"Protan\"")]
        [TestCase("'colorVision':'none'", "'colorVision':1", "'accessibility.colorVision' must be \"none\", \"protan\", \"deutan\" or \"tritan\" but was 1")]
        [TestCase("'colorVision':'none'", "'colorVision':null", "'accessibility.colorVision' must be \"none\", \"protan\", \"deutan\" or \"tritan\" but was null")]
        public void ABrokenColorVisionFallsBackToNoneAndKeepsTheOtherEntries(string from, string to, string reported)
        {
            var section = _defaultSection.Replace("'subtitleBackground':60", "'subtitleBackground':20").Replace(from, to);

            var loaded = ControlSettings.FromJson(WithSection(section), out var problems);

            Assert.That(problems, Is.EqualTo(Problems(reported)));
            Assert.That(
                loaded.Accessibility,
                Is.EqualTo(AccessibilitySettings.Default.With(AccessibilityValue.SubtitleBackgroundOpacity, 20)));
        }

        [Test]
        public void ReadWithAVersionReadsTheColorVisionOnlyFromVersionSeventeen()
        {
            var fields = new Dictionary<string, object>
            {
                ["subtitleSize"] = 100L,
                ["subtitleBackground"] = 60L,
                ["textScale"] = 100L,
                ["reducedMotionScale"] = 25L,
                ["reduceMotion"] = false,
                ["holdModes"] = new Dictionary<string, object>(),
                ["colorVision"] = "deutan",
            };
            var current = new List<string>();
            var sixteen = new List<string>();

            Assert.That(AccessibilitySettings.Read(fields, "a.", current).ColorVision, Is.EqualTo(ColorVisionMode.Deutan));
            Assert.That(AccessibilitySettings.Read(fields, 17, "a.", current).ColorVision, Is.EqualTo(ColorVisionMode.Deutan));
            Assert.That(current, Is.Empty);
            Assert.That(AccessibilitySettings.Read(fields, 16, "a.", sixteen).ColorVision, Is.EqualTo(ColorVisionMode.None));
            Assert.That(sixteen, Is.EqualTo(Problems("ignored unknown key 'a.colorVision'")));
            Assert.Throws<ArgumentOutOfRangeException>(() => AccessibilitySettings.Read(fields, 15, "a.", current));
            Assert.Throws<ArgumentOutOfRangeException>(() => AccessibilitySettings.Read(fields, 18, "a.", current));
        }

        private static string Json(string text)
        {
            return text.Replace('\'', '"');
        }

        private static string WithSection(string section)
        {
            return WithSection(section, ControlSettings.CurrentVersion);
        }

        private static string WithSection(string section, int version)
        {
            return Json(
                _versionFifteen
                    .Replace("'version':15", "'version':" + version.ToString(CultureInfo.InvariantCulture))
                    .Replace(",'game':{'level':6}", ",'accessibility':" + section));
        }

        // 定数配列を直接渡すと CA1861 になるので params で受ける
        private static string[] Problems(params string[] problems)
        {
            return problems;
        }
    }
}

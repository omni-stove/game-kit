using System;
using System.Linq;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Samples.Minimal.Tests
{
    public sealed class MinimalFeaturesTests
    {
        private static readonly DateTime _today = new DateTime(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc);

        private StringTable _en;
        private StringTable _ja;

        [SetUp]
        public void SetUp()
        {
            _en = MinimalTestData.Table(GameLanguage.English);
            _ja = MinimalTestData.Table(GameLanguage.Japanese);
        }

        [Test]
        public void TheTargetsLeftLineChangesBetweenOneAndTwoInEnglishOnly()
        {
            Assert.That(MinimalHud.TargetsLeftLine(_en, 1), Is.EqualTo("1 target left to break"));
            Assert.That(MinimalHud.TargetsLeftLine(_en, 2), Is.EqualTo("2 targets left to break"));
            Assert.That(MinimalHud.TargetsLeftLine(_en, 0), Is.EqualTo("0 targets left to break"));
            Assert.That(MinimalHud.TargetsLeftLine(_ja, 1), Is.EqualTo("壊す的は残り 1 個"));
            Assert.That(MinimalHud.TargetsLeftLine(_ja, 2), Is.EqualTo("壊す的は残り 2 個"));
        }

        [Test]
        public void TheClockIsWrittenInEachLanguagesTimeFormat()
        {
            Assert.That(MinimalHud.ClockLine(_en, 13.5f, 0), Is.EqualTo("Time of day 1:30 PM · day 1"));
            Assert.That(MinimalHud.ClockLine(_ja, 13.5f, 0), Is.EqualTo("時刻 13:30 ・ 1 日目"));
            Assert.That(MinimalHud.ClockLine(_ja, 7f, 2), Is.EqualTo("時刻 7:00 ・ 3 日目"));
        }

        [Test]
        public void TheSampleDayIsShortAndBrightAtNoonAndDimAtNight()
        {
            var spec = MinimalData.ReadTimeOfDay(MinimalTestData.Text(MinimalResources.TimeOfDayPath), MinimalResources.TimeOfDayPath);

            Assert.That(spec.DayLengthSeconds, Is.EqualTo(120f), "a whole day passes in two minutes, so the light changes during a round");
            Assert.That(spec.StartHours, Is.EqualTo(7f));
            Assert.That(spec.LightAt(12f).Intensity, Is.EqualTo(1.1f).Within(1e-4f));
            Assert.That(spec.LightAt(0f).Intensity, Is.EqualTo(0.35f).Within(1e-4f));

            var clock = new TimeOfDayClock(spec);
            clock.Advance(spec.DayLengthSeconds / 4f);
            Assert.That(clock.Hours, Is.EqualTo(13f).Within(1e-3f), "a quarter of the day is six hours");
        }

        [Test]
        public void TheSampleChallengesNameTextsInEveryLanguageAndPickOneDaily()
        {
            var spec = MinimalData.ReadChallenges(MinimalTestData.Text(MinimalResources.ChallengesPath), MinimalResources.ChallengesPath);

            Assert.That(spec.DailyCount, Is.EqualTo(1));
            Assert.That(spec.WeeklyCount, Is.Zero);
            Assert.That(spec.Challenges.Select(c => c.Stat), Is.EqualTo(new[] { PlayerStat.Kills, PlayerStat.MatchesPlayed, PlayerStat.MatchesWon }));
            foreach (var challenge in spec.Challenges)
            {
                Assert.That(_en.Contains(challenge.DisplayNameKey), Is.True, challenge.DisplayNameKey);
                Assert.That(_ja.Contains(challenge.DisplayNameKey), Is.True, challenge.DisplayNameKey);
            }

            var challenges = new MinimalChallenges(spec, ProgressionSpec.Default, new MemoryStorage());
            Assert.That(challenges.Today(_today), Is.Not.Null);
            Assert.That(challenges.Today(_today).Definition.Cadence, Is.EqualTo(ChallengeCadence.Daily));
        }

        [Test]
        public void BreakingTargetsCountsTowardsTodaysChallengeAndIsSaved()
        {
            var storage = new MemoryStorage();
            var challenges = new MinimalChallenges(BreakTwo(), ProgressionSpec.Default, storage);

            Assert.That(MinimalHud.ChallengeLine(_en, challenges.Today(_today)), Is.EqualTo("Today's challenge: Break targets 0 / 2"));

            var first = challenges.RecordBreak(_today);
            Assert.That(first.Completed, Is.Empty);
            Assert.That(challenges.Today(_today).Current, Is.EqualTo(1), "the first break of the day counts");

            var second = challenges.RecordBreak(_today.AddMinutes(1));
            Assert.That(second.Completed.Select(c => c.Id), Is.EqualTo(new[] { "test.break" }));
            Assert.That(second.Award.Xp, Is.EqualTo(50), "the award is the challenge reward");
            Assert.That(challenges.Profile.Xp, Is.EqualTo((2 * ProgressionSpec.DefaultKillXp) + 50), "each break also gives the kill xp");
            Assert.That(MinimalHud.ChallengeLine(_ja, challenges.Today(_today)), Is.EqualTo("今日の課題: 的を壊す 達成！"));

            challenges.Save();
            var restarted = new MinimalChallenges(BreakTwo(), ProgressionSpec.Default, storage);
            restarted.Load();
            Assert.That(restarted.Profile.Kills, Is.EqualTo(2));
            Assert.That(restarted.Today(_today).Completed, Is.True);

            Assert.That(restarted.Today(_today.AddDays(1)).Current, Is.Zero, "a new day starts counting again");
            Assert.That(restarted.Today(_today.AddDays(1)).Completed, Is.False);
        }

        [Test]
        public void ARoundCountsAsPlayedAndAWinAsWon()
        {
            var challenges = new MinimalChallenges(ChallengeSpec.Default, ProgressionSpec.Default, new MemoryStorage());

            challenges.RecordRound(MinimalOutcome.Died, _today);
            challenges.RecordRound(MinimalOutcome.Won, _today);

            Assert.That(challenges.Profile.Matches, Is.EqualTo(2));
            Assert.That(challenges.Profile.Wins, Is.EqualTo(1));
            Assert.Throws<ArgumentException>(() => challenges.RecordRound(MinimalOutcome.None, _today));
        }

        [Test]
        public void ABrokenChallengeSaveStartsFromNothingAndWarns()
        {
            var storage = new MemoryStorage();
            storage.Write(MinimalChallenges.ChallengesSlot, "{ not json");
            var warnings = new System.Collections.Generic.List<string>();

            var challenges = new MinimalChallenges(BreakTwo(), ProgressionSpec.Default, storage, warnings.Add);
            challenges.Load();

            Assert.That(challenges.State, Is.SameAs(ChallengeState.Empty));
            Assert.That(warnings, Has.Count.EqualTo(1));
            Assert.That(warnings[0], Does.StartWith("save slot 'minimal-challenges' could not be read"));
        }

        [Test]
        public void TheOfflinePlatformOwnsTheSupporterPackFromTheSampleData()
        {
            var ownership = MinimalData.ReadOwnership(MinimalTestData.Text(MinimalResources.OwnershipPath), MinimalResources.OwnershipPath);
            var platform = MinimalPlatform.Offline(ownership);

            Assert.That(platform.OwnsSupporter, Is.Null, "not asked yet");
            platform.CheckOwnership();

            Assert.That(platform.OwnsSupporter, Is.True);
            Assert.That(platform.OwnershipProblem, Is.Null);
            Assert.That(MinimalHud.SupporterLine(_en, platform.OwnsSupporter), Is.EqualTo("Supporter pack: owned"));
            Assert.That(MinimalHud.SupporterLine(_en, null), Is.Empty);

            var none = MinimalPlatform.Offline(PlatformOwnershipSpec.Default);
            none.CheckOwnership();
            Assert.That(none.OwnsSupporter, Is.False);
        }

        [Test]
        public void ThePresenceFollowsTheRoundAndOnlyChangesWhenTheRoundDoes()
        {
            var platform = MinimalPlatform.Offline(PlatformOwnershipSpec.Default);
            var changes = 0;
            platform.Presence.Changed += _ => changes++;
            var game = new MinimalGame(MinimalSpec.Default, MinimalFactions.Default);
            game.Start();

            platform.Show(game);
            platform.Show(game);

            Assert.That(changes, Is.EqualTo(1), "showing the same state twice tells the platform once");
            Assert.That(platform.Presence.Current.StatusKey, Is.EqualTo(MinimalPlatform.PresencePlayingKey));
            Assert.That(MinimalHud.PresenceLine(_en, platform.Presence.Current), Is.EqualTo("Shared status: Breaking targets (0 / 3)"));
            Assert.That(
                MinimalHud.PresenceLine(_ja, MinimalPlatform.PresenceOf(GameModeState.Ended, 3, 3)),
                Is.EqualTo("共有している状態: 次の回を待っている"));
            Assert.That(MinimalHud.PresenceLine(_en, PlatformPresence.None), Is.Empty);
        }

        [Test]
        public void TheOfflineInvitesRefuseToSend()
        {
            var platform = MinimalPlatform.Offline(PlatformOwnershipSpec.Default);
            string reason = null;

            platform.Invites.Send("friend", "session", error => reason = error);

            Assert.That(reason, Is.EqualTo(OfflinePlatformInvites.NoPlatformReason));
        }

        [Test]
        public void TheLoadingHintsFollowHowTheRoundEnded()
        {
            var spec = MinimalData.ReadLoadingHints(MinimalTestData.Text(MinimalResources.LoadingHintsPath), MinimalResources.LoadingHintsPath);
            var picker = new LoadingHintPicker(spec);

            var afterWin = picker.Candidates(MinimalLoading.TagsFor(MinimalOutcome.Won)).Select(h => h.TextKey).ToArray();
            Assert.That(afterWin, Does.Contain("minimal.hint.tip.faster"));
            Assert.That(afterWin, Does.Not.Contain("minimal.hint.tip.edges"));
            Assert.That(afterWin, Does.Contain("minimal.hint.tip.friendly"));

            var afterFall = picker.Candidates(MinimalLoading.TagsFor(MinimalOutcome.Died)).Select(h => h.TextKey).ToArray();
            Assert.That(afterFall, Does.Contain("minimal.hint.tip.edges"));
            Assert.That(afterFall, Does.Not.Contain("minimal.hint.tip.faster"));

            Assert.That(picker.Pick(MinimalLoading.TagsFor(MinimalOutcome.None), 0.0).TextKey, Is.EqualTo("minimal.hint.tip.friendly"));
            Assert.That(
                picker.Pick(MinimalLoading.TagsFor(MinimalOutcome.None), 0.0).TextKey,
                Is.EqualTo("minimal.hint.tip.charges"),
                "the same hint is not shown twice in a row");

            foreach (var key in spec.TextKeys)
            {
                Assert.That(_en.Contains(key), Is.True, key);
                Assert.That(_ja.Contains(key), Is.True, key);
            }
        }

        [Test]
        public void TheSamplePalettesKeepTheStandInColorsAndChangeThemForEachColorVisionMode()
        {
            var palettes = MinimalData.ReadPalettes(MinimalTestData.Text(MinimalResources.PalettesPath), MinimalResources.PalettesPath);
            var standard = TeamPalette.For(ColorPalette.Standard, ColorVisionMode.None, palettes);

            AssertColor(MinimalColors.ToColor(standard.Friendly), MinimalStage.FriendlyTargetColor);
            AssertColor(MinimalColors.ToColor(standard.Enemy), MinimalStage.TargetColor);
            foreach (var mode in new[] { ColorVisionMode.Protan, ColorVisionMode.Deutan, ColorVisionMode.Tritan })
            {
                var vision = TeamPalette.For(ColorPalette.Standard, mode, palettes);
                Assert.That(vision.Friendly, Is.Not.EqualTo(standard.Friendly), mode.ToString());
                Assert.That(vision.Enemy, Is.Not.EqualTo(standard.Enemy), mode.ToString());
                Assert.That(vision.UsesMarks, Is.True, mode + " also marks the sides by shape");
            }

            Assert.That(TeamPalette.For(ColorPalette.Standard, ColorVisionMode.Protan, palettes).Friendly, Is.EqualTo(PaletteColor.FromBytes(0x56, 0xB4, 0xE9)));
        }

        [Test]
        public void ChangingTheColorVisionModeIsSavedAndRetintsTheTargets()
        {
            var key = "GameKit.Minimal.Tests.ControlSettings." + Guid.NewGuid().ToString("N");
            var palettes = MinimalData.ReadPalettes(MinimalTestData.Text(MinimalResources.PalettesPath), MinimalResources.PalettesPath);
            var friendly = new[] { false, true, false, false, false };
            var stage = MinimalStage.Create(MinimalSpec.Default, new MinimalLook(), friendly);
            try
            {
                var colors = new MinimalColors(palettes, key);
                Assert.That(colors.Mode, Is.EqualTo(ColorVisionMode.None));
                var changes = 0;
                colors.Changed += () => changes++;

                Assert.That(colors.SelectNext(), Is.EqualTo(ColorVisionMode.Protan));
                Assert.That(stage.TintTargets(colors.Friendly, colors.Enemy), Is.EqualTo(5));

                AssertColor(Tint(stage, 1), MinimalColors.ToColor(PaletteColor.FromBytes(0x56, 0xB4, 0xE9)));
                AssertColor(Tint(stage, 0), MinimalColors.ToColor(PaletteColor.FromBytes(0xE6, 0x9F, 0x00)));
                Assert.That(changes, Is.EqualTo(1));
                Assert.That(new MinimalColors(palettes, key).Mode, Is.EqualTo(ColorVisionMode.Protan), "the mode is kept for the next start");
                Assert.That(MinimalColors.Next(ColorVisionMode.Tritan), Is.EqualTo(ColorVisionMode.None), "the modes go round");
                Assert.That(MinimalColors.DefaultSettingsKey, Is.Not.EqualTo(ControlSettingsStore.DefaultKey));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(stage.gameObject);
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void TheColorVisionModeHasTextInEveryLanguage()
        {
            Assert.That(
                _en.Format(MinimalTextKeys.ColorVision, _en.Get(MinimalTextKeys.ColorVisionKey(ColorVisionMode.Deutan)), "C"),
                Is.EqualTo("Color vision deutan (C to change)"));
            Assert.That(
                _ja.Format(MinimalTextKeys.ColorVision, _ja.Get(MinimalTextKeys.ColorVisionKey(ColorVisionMode.None)), "C"),
                Is.EqualTo("色覚 標準 (C で切り替え)"));
        }

        [Test]
        public void EveryTouchControlReachesAPadControlOfTheSampleActions()
        {
            var spec = MinimalData.ReadTouchControls(MinimalTestData.Text(MinimalResources.TouchControlsPath), MinimalResources.TouchControlsPath);
            var key = "GameKit.Minimal.Tests.Touch." + Guid.NewGuid().ToString("N");
            var controls = MinimalControls.Load(MinimalTestData.Text(MinimalResources.InputActionsPath), key);
            try
            {
                Assert.That(spec.Sticks.Select(s => s.Action), Is.EqualTo(new[] { MinimalControls.MoveAction }));
                Assert.That(
                    spec.Buttons.Select(b => b.Action),
                    Is.EqualTo(new[]
                    {
                        MinimalControls.JumpAction,
                        MinimalControls.AttackAction,
                        MinimalControls.AcceptAction,
                        MinimalControls.DeclineAction,
                        MinimalControls.ResumeAction,
                        MinimalControls.SkipEventAction,
                        MinimalControls.AdvanceAction,
                        MinimalControls.EquipAction,
                        MinimalControls.CraftAction,
                        MinimalControls.DestinationAction,
                        MinimalControls.TravelAction,
                    }),
                    "the consent, the pause, the opening story, the gear and the travel can be used by touch too");
                foreach (var stick in spec.Sticks)
                {
                    var action = controls.Actions.FindAction(stick.Action, true);
                    Assert.That(TouchControlBinding.FindPath(action, TouchControlBinding.StickLayout), Is.EqualTo("<Gamepad>/leftStick"));
                }

                foreach (var button in spec.Buttons)
                {
                    var action = controls.Actions.FindAction(button.Action, true);
                    Assert.That(TouchControlBinding.FindPath(action, TouchControlBinding.ButtonLayout), Is.Not.Null, button.Id);
                }
            }
            finally
            {
                controls.Dispose();
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void TheTouchControlsAreBuiltForEveryStickAndButton()
        {
            var spec = MinimalData.ReadTouchControls(MinimalTestData.Text(MinimalResources.TouchControlsPath), MinimalResources.TouchControlsPath);
            var key = "GameKit.Minimal.Tests.TouchBuild." + Guid.NewGuid().ToString("N");
            var controls = MinimalControls.Load(MinimalTestData.Text(MinimalResources.InputActionsPath), key);
            var root = MinimalTouch.Build(null, spec, controls.Actions);
            try
            {
                Assert.That(root.name, Is.EqualTo(MinimalTouch.RootName));
                var sticks = root.GetComponentsInChildren<TouchStick>(true);
                var buttons = root.GetComponentsInChildren<TouchButton>(true);
                Assert.That(sticks.Select(s => s.ControlId), Is.EqualTo(spec.Sticks.Select(s => s.Id)));
                Assert.That(buttons.Select(b => b.ControlId), Is.EqualTo(spec.Buttons.Select(b => b.Id)));
                Assert.That(sticks.Concat<OnScreenTouchControl>(buttons).All(c => c.Actions == controls.Actions), Is.True, "they read the sample actions, not the project's");
                Assert.That(sticks[0].Spec, Is.SameAs(spec));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                controls.Dispose();
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void TheSamplePausesOnEveryCauseAndNamesItInTheHud()
        {
            var spec = MinimalData.ReadAutoPause(MinimalTestData.Text(MinimalResources.AutoPausePath), MinimalResources.AutoPausePath);

            foreach (AutoPauseCause cause in Enum.GetValues(typeof(AutoPauseCause)))
            {
                Assert.That(spec.Pauses(cause), Is.True, cause.ToString());
                Assert.That(_en.Contains(MinimalTextKeys.PauseCauseKey(cause)), Is.True, cause.ToString());
            }

            Assert.That(
                MinimalHud.PauseLines(_en, AutoPauseCause.FocusLost, "P"),
                Is.EqualTo("Paused: the window lost focus\nP to resume"));
            Assert.That(
                MinimalHud.PauseLines(_ja, AutoPauseCause.ControllerLost, "P"),
                Is.EqualTo("一時停止: コントローラーが外れた\nP で再開"));
        }

        [Test]
        public void LosingTheFocusOpensThePauseAndOnlyThePlayerClosesIt()
        {
            var host = new GameObject("AutoPauseHost");
            var timeScale = Time.timeScale;
            try
            {
                var pauser = host.AddComponent<AutoPauser>();
                pauser.Use(MinimalData.ReadAutoPause(MinimalTestData.Text(MinimalResources.AutoPausePath), MinimalResources.AutoPausePath));
                AutoPauseCause? opened = null;
                pauser.Opened += cause => opened = cause;

                Assert.That(pauser.OnFocusChanged(false), Is.True);
                Assert.That(opened, Is.EqualTo(AutoPauseCause.FocusLost));
                Assert.That(Time.timeScale, Is.Zero);
                Assert.That(pauser.OnFocusChanged(true), Is.False, "coming back does not resume by itself");
                Assert.That(pauser.IsOpen, Is.True);

                Assert.That(pauser.Close(), Is.True);
                Assert.That(Time.timeScale, Is.EqualTo(timeScale));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
                Time.timeScale = timeScale;
            }
        }

        [Test]
        public void TheConsentScreenShowsTheDocumentAndHowToAnswer()
        {
            var consent = new MinimalConsent(
                MinimalData.ReadConsent(MinimalTestData.Text(MinimalResources.ConsentPath), MinimalResources.ConsentPath), new MemoryStorage());

            Assert.That(
                MinimalHud.ConsentLines(consent, _en, "Y", "N"),
                Is.EqualTo(
                    "Before you play (1 of 3)\nEnd user license agreement\nThis sample is provided as is for trying out the game kit.\n"
                    + "You need to accept this to play.\nY to accept · N to decline"));
            consent.Answer(true);
            Assert.That(MinimalHud.ConsentLines(consent, _ja, "Y", "N"), Does.StartWith("遊ぶ前に (2 / 3)\nテレメトリ\n"));
            Assert.That(MinimalHud.ConsentLines(consent, _ja, "Y", "N"), Does.Contain("断っても遊べる。"));
            Assert.That(MinimalHud.ConsentStatusLine(consent, _en), Is.EqualTo("Telemetry off · Cloud save off"));

            consent.Answer(true);
            consent.Answer(false);
            Assert.That(MinimalHud.ConsentLines(consent, _en, "Y", "N"), Is.Empty);
            Assert.That(MinimalHud.ConsentStatusLine(consent, _en), Is.EqualTo("Telemetry on · Cloud save off"));
        }

        private static ChallengeSpec BreakTwo()
        {
            return new ChallengeSpec(
                new[] { new ChallengeDefinition("test.break", "minimal.challenge.break", null, ChallengeCadence.Daily, PlayerStat.Kills, 2, 50) },
                dailyCount: 1,
                weeklyCount: 0);
        }

        private static Color Tint(MinimalStage stage, int target)
        {
            return stage.Targets[target].Find(MinimalStage.BodyName).GetComponent<StandInTint>().Color;
        }

        private static void AssertColor(Color actual, Color expected)
        {
            Assert.That(actual.r, Is.EqualTo(expected.r).Within(1e-4f));
            Assert.That(actual.g, Is.EqualTo(expected.g).Within(1e-4f));
            Assert.That(actual.b, Is.EqualTo(expected.b).Within(1e-4f));
        }
    }
}

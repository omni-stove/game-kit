using System;
using System.Globalization;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Samples.Minimal
{
    // IMGUI で描くのは、core が uGUI や UI Toolkit のパッケージに依存せず、core だけのプロジェクトで文を出すため。
    [RequireComponent(typeof(MinimalBootstrap))]
    public sealed class MinimalHud : MonoBehaviour
    {
        public const float NoticeSeconds = 1.5f;

        private const float _margin = 12f;
        private const float _width = 520f;
        private const float _subtitleHeight = 40f;

        private MinimalBootstrap _bootstrap;
        private string _noticeKey;
        private float _noticeUntil;

        public static string Seconds(double seconds)
        {
            return seconds.ToString("0.00", CultureInfo.InvariantCulture);
        }

        public static string Lines(MinimalBootstrap bootstrap)
        {
            if (bootstrap == null)
            {
                throw new ArgumentNullException(nameof(bootstrap));
            }

            if (!bootstrap.IsReady)
            {
                return bootstrap.Texts != null ? bootstrap.Texts.Table.Get(MinimalTextKeys.LoadFailed) : MinimalTextKeys.LoadFailed;
            }

            var table = bootstrap.Texts.Table;
            var game = bootstrap.Game;
            var controls = bootstrap.Controls;
            if (controls.IsRebinding)
            {
                return table.Get(MinimalTextKeys.RebindWaiting);
            }

            var hints = bootstrap.Hints;
            if (bootstrap.Consent.IsAsking)
            {
                return ConsentLines(bootstrap.Consent, table, hints.Display(controls.Accept, table), hints.Display(controls.Decline, table))
                    + "\n\n" + LanguageLine(bootstrap, table);
            }

            // カットの間は試合がまだ始まっていないので、体力や残り時間を出さず、飛ばし方だけを出す。字幕は OnGUI が下に出す。
            var opening = bootstrap.Opening;
            if (opening != null && opening.IsPlaying)
            {
                var skip = SkipLine(table, opening.CanSkip, hints.Display(controls.Skip, table));
                return bootstrap.IsPaused ? PauseLines(table, bootstrap.PauseCause, hints.Display(controls.Resume, table)) + "\n\n" + skip : skip;
            }

            var record = bootstrap.Record;
            var best = record.BestClearMilliseconds.HasValue
                ? table.Format(MinimalTextKeys.Best, Seconds(record.BestClearMilliseconds.Value / 1000d))
                : table.Get(MinimalTextKeys.BestNone);
            var muted = bootstrap.Volume != null && bootstrap.Volume.IsMuted(VolumeChannel.Master);
            var utcNow = DateTime.UtcNow;
            var lines = new[]
            {
                table.Format(MinimalTextKeys.Health, game.Health.Current, game.Health.Max),
                table.Format(MinimalTextKeys.Targets, game.BrokenCount, game.Spec.TargetsToWin),
                TargetsLeftLine(table, Math.Max(0, game.Spec.TargetsToWin - game.BrokenCount)),
                table.Format(MinimalTextKeys.Time, Mathf.CeilToInt(game.RemainingSeconds)),
                bootstrap.TimeOfDay != null ? ClockLine(table, bootstrap.TimeOfDay.Hours, bootstrap.TimeOfDay.Day) : string.Empty,
                ChallengeLine(table, bootstrap.Challenges.Today(utcNow)),
                table.Format(MinimalTextKeys.Attack, game.AttackCooldown.Charges, game.AttackCooldown.Spec.MaxCharges),
                table.Format(MinimalTextKeys.Item, table.Get(game.Spec.TrophyNameKey), game.TrophyCount),
                table.Format(MinimalTextKeys.Record, record.Plays, record.Wins, best),
                table.Format(
                    MinimalTextKeys.Controls,
                    hints.Display(controls.Move, table),
                    hints.Display(controls.Jump, table),
                    hints.Display(controls.Attack, table)),
                LanguageLine(bootstrap, table),
                table.Format(MinimalTextKeys.Rebind, hints.Display(controls.Rebind, table), hints.Display(controls.ResetBindings, table)),
                table.Format(
                    MinimalTextKeys.Mute,
                    hints.Display(controls.Mute, table),
                    table.Get(muted ? MinimalTextKeys.MuteOn : MinimalTextKeys.MuteOff)),
                table.Format(
                    MinimalTextKeys.ColorVision,
                    table.Get(MinimalTextKeys.ColorVisionKey(bootstrap.Colors.Mode)),
                    hints.Display(controls.ColorVision, table)),
                ConsentStatusLine(bootstrap.Consent, table),
                SupporterLine(table, bootstrap.Platform.OwnsSupporter),
                PresenceLine(table, bootstrap.Platform.Presence.Current),
            };
            var text = string.Join("\n", Array.FindAll(lines, line => line.Length > 0));
            if (bootstrap.IsPaused)
            {
                text = PauseLines(table, bootstrap.PauseCause, hints.Display(controls.Resume, table)) + "\n\n" + text;
            }

            var outcome = MinimalTextKeys.OutcomeKey(game.Outcome);
            if (game.State == GameModeState.Ended && outcome != null && !bootstrap.IsSwitching)
            {
                text += "\n\n" + table.Format(outcome, Seconds(game.ElapsedSeconds));
                text += "\n" + table.Format(MinimalTextKeys.Restart, hints.Display(controls.Restart, table));
            }

            return text;
        }

        // 言語の規則 (languages.json の plural) が形を選ぶので、英語では 1 個と 2 個で文が変わり、日本語では変わらない。
        public static string TargetsLeftLine(StringTable table, int left)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            return table.FormatPlural(MinimalTextKeys.TargetsLeft, left, left);
        }

        // 時刻は日付の書式 (t) で出し、言語ごとの 12 時間・24 時間の書き方に任せる。日付は 0 から数えるので 1 を足して出す。
        public static string ClockLine(StringTable table, float hours, int day)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            var minutes = Mathf.Clamp(Mathf.FloorToInt(hours * 60f), 0, (24 * 60) - 1);
            return table.Format(MinimalTextKeys.Clock, DateTime.MinValue.AddMinutes(minutes), day + 1);
        }

        public static string ChallengeLine(StringTable table, ChallengeProgress today)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (today == null)
            {
                return table.Get(MinimalTextKeys.ChallengeNone);
            }

            var name = table.Get(today.Definition.DisplayNameKey);
            return today.Completed
                ? table.Format(MinimalTextKeys.ChallengeDone, name)
                : table.Format(MinimalTextKeys.Challenge, name, Math.Min(today.Current, today.Target), today.Target);
        }

        public static string ConsentLines(MinimalConsent consent, StringTable table, string acceptHint, string declineHint)
        {
            if (consent == null)
            {
                throw new ArgumentNullException(nameof(consent));
            }

            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            var document = consent.Current;
            if (document == null)
            {
                return string.Empty;
            }

            return string.Join(
                "\n",
                table.Format(MinimalTextKeys.ConsentHeader, consent.CurrentNumber, consent.DocumentCount),
                table.Get(document.TitleKey),
                table.Get(document.BodyKey),
                table.Get(document.Required ? MinimalTextKeys.ConsentRequired : MinimalTextKeys.ConsentOptional),
                table.Format(MinimalTextKeys.ConsentPrompt, acceptHint, declineHint));
        }

        public static string ConsentStatusLine(MinimalConsent consent, StringTable table)
        {
            if (consent == null)
            {
                throw new ArgumentNullException(nameof(consent));
            }

            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            return table.Format(
                MinimalTextKeys.ConsentStatus,
                table.Get(consent.TelemetryAllowed ? MinimalTextKeys.ConsentOn : MinimalTextKeys.ConsentOff),
                table.Get(consent.CloudSaveAllowed ? MinimalTextKeys.ConsentOn : MinimalTextKeys.ConsentOff));
        }

        // 答えがまだ返っていないうちは行を出さない。
        public static string SupporterLine(StringTable table, bool? owned)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            return owned.HasValue
                ? table.Format(MinimalTextKeys.Supporter, table.Get(owned.Value ? MinimalTextKeys.Owned : MinimalTextKeys.NotOwned))
                : string.Empty;
        }

        public static string PresenceLine(StringTable table, PlatformPresence presence)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (presence == null || presence.IsNone)
            {
                return string.Empty;
            }

            return table.Format(MinimalTextKeys.Presence, MinimalPlatform.Describe(presence, table));
        }

        // 頭の飛ばせない間に飛ばし方を出すと、押しても飛ばないので、飛ばせるようになってから出す。
        public static string SkipLine(StringTable table, bool canSkip, string skipHint)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            return canSkip ? table.Format(MinimalTextKeys.CutsceneSkip, skipHint) : string.Empty;
        }

        public static string SubtitleLine(StringTable table, MinimalOpening opening)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            return opening != null && opening.IsPlaying && opening.SubtitleKey != null ? table.Get(opening.SubtitleKey) : string.Empty;
        }

        public static string PauseLines(StringTable table, AutoPauseCause? cause, string resumeHint)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            var title = cause.HasValue
                ? table.Format(MinimalTextKeys.Paused, table.Get(MinimalTextKeys.PauseCauseKey(cause.Value)))
                : table.Format(MinimalTextKeys.Paused, string.Empty);
            return title + "\n" + table.Format(MinimalTextKeys.PauseResume, resumeHint);
        }

        private static string LanguageLine(MinimalBootstrap bootstrap, StringTable table)
        {
            return table.Format(
                MinimalTextKeys.Language,
                bootstrap.Texts.NativeName(bootstrap.Texts.Language),
                bootstrap.Hints.Display(bootstrap.Controls.Language, table));
        }

        private void Awake()
        {
            _bootstrap = GetComponent<MinimalBootstrap>();
        }

        private void OnEnable()
        {
            if (_bootstrap == null)
            {
                _bootstrap = GetComponent<MinimalBootstrap>();
            }

            _bootstrap.TargetBroken += OnTargetBroken;
            _bootstrap.TargetSpared += OnTargetSpared;
            _bootstrap.PlayerFell += OnPlayerFell;
        }

        private void OnDisable()
        {
            _bootstrap.TargetBroken -= OnTargetBroken;
            _bootstrap.TargetSpared -= OnTargetSpared;
            _bootstrap.PlayerFell -= OnPlayerFell;
        }

        private void OnGUI()
        {
            var text = Lines(_bootstrap);
            if (_noticeKey != null && Time.time < _noticeUntil && _bootstrap.Texts != null)
            {
                text += "\n\n" + _bootstrap.Texts.Table.Get(_noticeKey);
            }

            GUILayout.BeginArea(new Rect(_margin, _margin, _width, Screen.height - (_margin * 2f)));
            GUILayout.Label(text);
            GUILayout.EndArea();

            var subtitle = _bootstrap.Texts != null ? SubtitleLine(_bootstrap.Texts.Table, _bootstrap.Opening) : string.Empty;
            if (subtitle.Length > 0)
            {
                var width = Mathf.Min(_width, Screen.width - (_margin * 2f));
                GUI.Box(new Rect((Screen.width - width) * 0.5f, Screen.height - _subtitleHeight - _margin, width, _subtitleHeight), subtitle);
            }
        }

        private void OnTargetBroken(MinimalTarget target)
        {
            Notice(MinimalTextKeys.Broken);
        }

        private void OnTargetSpared(MinimalTarget target)
        {
            Notice(MinimalTextKeys.Spared);
        }

        private void OnPlayerFell()
        {
            Notice(MinimalTextKeys.Fell);
        }

        private void Notice(string key)
        {
            _noticeKey = key;
            _noticeUntil = Time.time + NoticeSeconds;
        }
    }
}

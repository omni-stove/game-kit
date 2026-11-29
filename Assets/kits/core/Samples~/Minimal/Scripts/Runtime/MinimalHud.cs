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
            var record = bootstrap.Record;
            var best = record.BestClearMilliseconds.HasValue
                ? table.Format(MinimalTextKeys.Best, Seconds(record.BestClearMilliseconds.Value / 1000d))
                : table.Get(MinimalTextKeys.BestNone);
            var muted = bootstrap.Volume != null && bootstrap.Volume.IsMuted(VolumeChannel.Master);
            var lines = new[]
            {
                table.Format(MinimalTextKeys.Health, game.Health.Current, game.Health.Max),
                table.Format(MinimalTextKeys.Targets, game.BrokenCount, game.Spec.TargetsToWin),
                table.Format(MinimalTextKeys.Time, Mathf.CeilToInt(game.RemainingSeconds)),
                table.Format(MinimalTextKeys.Attack, game.AttackCooldown.Charges, game.AttackCooldown.Spec.MaxCharges),
                table.Format(MinimalTextKeys.Item, table.Get(game.Spec.TrophyNameKey), game.TrophyCount),
                table.Format(MinimalTextKeys.Record, record.Plays, record.Wins, best),
                table.Format(
                    MinimalTextKeys.Controls,
                    hints.Display(controls.Move, table),
                    hints.Display(controls.Jump, table),
                    hints.Display(controls.Attack, table)),
                table.Format(
                    MinimalTextKeys.Language,
                    bootstrap.Texts.NativeName(bootstrap.Texts.Language),
                    hints.Display(controls.Language, table)),
                table.Format(MinimalTextKeys.Rebind, hints.Display(controls.Rebind, table), hints.Display(controls.ResetBindings, table)),
                table.Format(
                    MinimalTextKeys.Mute,
                    hints.Display(controls.Mute, table),
                    table.Get(muted ? MinimalTextKeys.MuteOn : MinimalTextKeys.MuteOff)),
            };
            var text = string.Join("\n", lines);

            var outcome = MinimalTextKeys.OutcomeKey(game.Outcome);
            if (game.State == GameModeState.Ended && outcome != null && !bootstrap.IsSwitching)
            {
                text += "\n\n" + table.Format(outcome, Seconds(game.ElapsedSeconds));
                text += "\n" + table.Format(MinimalTextKeys.Restart, hints.Display(controls.Restart, table));
            }

            return text;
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

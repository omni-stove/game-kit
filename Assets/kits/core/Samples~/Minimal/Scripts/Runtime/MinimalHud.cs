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

            var record = bootstrap.Record;
            var best = record.BestClearMilliseconds.HasValue
                ? table.Format(MinimalTextKeys.Best, Seconds(record.BestClearMilliseconds.Value / 1000d))
                : table.Get(MinimalTextKeys.BestNone);
            var lines = new[]
            {
                table.Format(MinimalTextKeys.Health, game.Health.Current, game.Health.Max),
                table.Format(MinimalTextKeys.Targets, game.BrokenCount, game.Spec.TargetsToWin),
                table.Format(MinimalTextKeys.Time, Mathf.CeilToInt(game.RemainingSeconds)),
                table.Format(MinimalTextKeys.Item, table.Get(game.Spec.TrophyNameKey), game.TrophyCount),
                table.Format(MinimalTextKeys.Record, record.Plays, record.Wins, best),
                table.Format(
                    MinimalTextKeys.Controls,
                    controls.DisplayOf(controls.Move),
                    controls.DisplayOf(controls.Jump),
                    controls.DisplayOf(controls.Attack)),
                table.Format(
                    MinimalTextKeys.Language,
                    bootstrap.Texts.NativeName(bootstrap.Texts.Language),
                    controls.DisplayOf(controls.Language)),
                table.Format(MinimalTextKeys.Rebind, controls.DisplayOf(controls.Rebind), controls.DisplayOf(controls.ResetBindings)),
            };
            var text = string.Join("\n", lines);

            var outcome = MinimalTextKeys.OutcomeKey(game.Outcome);
            if (game.State == GameModeState.Ended && outcome != null)
            {
                text += "\n\n" + table.Format(outcome, Seconds(game.ElapsedSeconds));
                text += "\n" + table.Format(MinimalTextKeys.Restart, controls.DisplayOf(controls.Restart));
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
            _bootstrap.PlayerFell += OnPlayerFell;
        }

        private void OnDisable()
        {
            _bootstrap.TargetBroken -= OnTargetBroken;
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

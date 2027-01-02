using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Samples.Minimal
{
    // IMGUI で描くのは、core が uGUI や UI Toolkit のパッケージに依存せず、core だけのプロジェクトで文を出すため。
    [RequireComponent(typeof(MinimalBootstrap))]
    public sealed class MinimalHud : MonoBehaviour
    {
        private const float _margin = 12f;
        private const float _width = 520f;
        private const float _choiceWidth = 360f;
        private const float _choiceHeight = 36f;

        private MinimalBootstrap _bootstrap;
        private string _noticeKey;
        private string _noticeNameKey;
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

            // ストーリーの間は試合がまだ始まっていないので、体力や残り時間を出さず、台詞の進め方だけを出す。台詞は MessageWindow が、選択肢は OnGUI が出す。
            var opening = bootstrap.Opening;
            if (opening != null && opening.IsPlaying)
            {
                var story = StoryLines(
                    table,
                    opening.Window.Auto,
                    opening.Window.Skip,
                    hints.Display(controls.Advance, table),
                    hints.Display(controls.AutoAdvance, table),
                    hints.Display(controls.SkipRead, table),
                    hints.Display(controls.SkipAll, table),
                    hints.Display(controls.SkipEvent, table));
                if (opening.IsChoosing)
                {
                    story += "\n" + table.Format(MinimalTextKeys.StoryChoose, hints.Display(controls.Move, table), hints.Display(controls.Advance, table));
                }

                return bootstrap.IsPaused ? PauseLines(table, bootstrap.PauseCause, hints.Display(controls.Resume, table)) + "\n\n" + story : story;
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
                CarryingLine(table, game),
                StatsLine(table, game),
                EquipmentLine(table, game, hints.Display(controls.Equip, table)),
                RecipeLines(table, game, hints.Display(controls.Craft, table)),
                bootstrap.Discovery != null ? CodexLine(table, bootstrap.Discovery) : string.Empty,
                bootstrap.Discovery != null ? ExploredLine(table, bootstrap.Discovery) : string.Empty,
                bootstrap.Discovery != null
                    ? TravelLine(table, bootstrap.Discovery, hints.Display(controls.Destination, table), hints.Display(controls.Travel, table))
                    : string.Empty,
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

        public static string StatsLine(StringTable table, MinimalGame game)
        {
            Require(table, game);
            return table.Format(MinimalTextKeys.Stats, game.MoveSpeed, game.JumpSpeed);
        }

        // キーで替えるのは最初のスロットだけ (MinimalGame.CycleEquipment) なので、その行だけを出す。
        public static string EquipmentLine(StringTable table, MinimalGame game, string equipHint)
        {
            Require(table, game);
            var slots = game.Equipment.Spec.Slots;
            if (slots.Count == 0)
            {
                return string.Empty;
            }

            var itemId = game.Equipment.ItemIn(slots[0].Id);
            var item = itemId != null ? ItemName(table, game.Inventory.Catalog, itemId) : table.Get(MinimalTextKeys.EquippedNone);
            return table.Format(MinimalTextKeys.Equipped, NameOf(table, slots[0].NameKey, slots[0].Id), item, equipHint);
        }

        // かけらは上の行に出すので、ここには他の持ち物だけを並べる。
        public static string CarryingLine(StringTable table, MinimalGame game)
        {
            Require(table, game);
            if (game.Inventory.Catalog.Items.Count <= 1)
            {
                return string.Empty;
            }

            var parts = new List<string>();
            foreach (var item in game.Inventory.Catalog.Items)
            {
                var count = game.Inventory.CountOf(item.Id);
                if (count > 0 && !string.Equals(item.Id, game.Spec.TrophyItemId, StringComparison.Ordinal))
                {
                    parts.Add(table.Format(MinimalTextKeys.Item, NameOf(table, item.NameKey, item.Id), count));
                }
            }

            return table.Format(
                MinimalTextKeys.Carrying,
                parts.Count > 0 ? string.Join(table.Get(MinimalTextKeys.Separator), parts) : table.Get(MinimalTextKeys.CarryingNone));
        }

        public static string RecipeLines(StringTable table, MinimalGame game, string craftHint)
        {
            Require(table, game);
            var crafting = game.Crafting;
            if (crafting.IsCrafting)
            {
                var current = crafting.Current;
                return table.Format(MinimalTextKeys.Crafting, RecipeName(table, game, current), Mathf.FloorToInt(crafting.Progress * 100f));
            }

            var lines = new List<string>();
            foreach (var recipe in crafting.Recipes.Recipes)
            {
                var materials = new List<string>();
                foreach (var material in recipe.Materials)
                {
                    materials.Add(table.Format(
                        MinimalTextKeys.Material,
                        ItemName(table, game.Inventory.Catalog, material.ItemId),
                        Math.Min(game.Inventory.CountOf(material.ItemId), material.Count),
                        material.Count));
                }

                lines.Add(table.Format(MinimalTextKeys.Recipe, RecipeName(table, game, recipe), string.Join(table.Get(MinimalTextKeys.Separator), materials), craftHint));
            }

            return string.Join("\n", lines);
        }

        public static string CodexLine(StringTable table, MinimalDiscovery discovery)
        {
            Require(table, discovery);
            return table.Format(MinimalTextKeys.Codex, Percent(discovery.CodexFraction), discovery.CodexCompleted, discovery.CodexTotal);
        }

        public static string ExploredLine(StringTable table, MinimalDiscovery discovery)
        {
            Require(table, discovery);
            return table.Format(MinimalTextKeys.Explored, Percent(discovery.ExploredFraction));
        }

        public static string TravelLine(StringTable table, MinimalDiscovery discovery, string chooseHint, string goHint)
        {
            Require(table, discovery);
            var destination = discovery.Destination;
            return destination == null
                ? table.Get(MinimalTextKeys.TravelNone)
                : table.Format(MinimalTextKeys.Travel, NameOf(table, destination.NameKey, destination.Id), chooseHint, goHint);
        }

        // 割合は切り捨てて出し、全部埋まるまで 100% と出さない。
        public static int Percent(float fraction)
        {
            return Mathf.Clamp(Mathf.FloorToInt((fraction * 100f) + 1e-4f), 0, 100);
        }

        // 名前のキーを書いていない物は、空の文を出さずに Id を出し、data の書き漏れに気づけるようにする。
        public static string NameOf(StringTable table, string nameKey, string id)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            return string.IsNullOrEmpty(nameKey) ? id : table.Get(nameKey);
        }

        private static string ItemName(StringTable table, ItemCatalog catalog, string itemId)
        {
            return catalog.TryFind(itemId, out var item) ? NameOf(table, item.NameKey, item.Id) : itemId;
        }

        private static string RecipeName(StringTable table, MinimalGame game, Recipe recipe)
        {
            return string.IsNullOrEmpty(recipe.NameKey) ? ItemName(table, game.Inventory.Catalog, recipe.OutputItemId) : table.Get(recipe.NameKey);
        }

        private static void Require(StringTable table, object source)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }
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

        public static string StoryLines(
            StringTable table, bool auto, MessageSkipMode skip, string advanceHint, string autoHint, string skipReadHint, string skipAllHint, string skipEventHint)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            var text = table.Format(
                MinimalTextKeys.StoryControls,
                advanceHint,
                autoHint,
                table.Get(auto ? MinimalTextKeys.StoryOn : MinimalTextKeys.StoryOff),
                skipReadHint,
                skipAllHint,
                skipEventHint);
            var skipping = MinimalTextKeys.StorySkippingKey(skip);
            return skipping != null ? text + "\n" + table.Get(skipping) : text;
        }

        public static IReadOnlyList<string> ChoiceLines(StringTable table, IReadOnlyList<StoryOption> options, int selected)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            var lines = new string[options.Count];
            for (var i = 0; i < options.Count; i++)
            {
                lines[i] = table.Format(i == selected ? MinimalTextKeys.StoryOptionSelected : MinimalTextKeys.StoryOption, table.Get(options[i].LineKey));
            }

            return lines;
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

        public static string NoticeLine(StringTable table, string key, string nameKey)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (nameKey == null)
            {
                return table.Get(key);
            }

            return table.Format(key, nameKey.Length > 0 ? table.Get(nameKey) : string.Empty);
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
            _bootstrap.Noticed += Notice;
        }

        private void OnDisable()
        {
            _bootstrap.TargetBroken -= OnTargetBroken;
            _bootstrap.TargetSpared -= OnTargetSpared;
            _bootstrap.PlayerFell -= OnPlayerFell;
            _bootstrap.Noticed -= Notice;
        }

        private void OnGUI()
        {
            var text = Lines(_bootstrap);
            if (_noticeKey != null && Time.time < _noticeUntil && _bootstrap.Texts != null)
            {
                text += "\n\n" + NoticeLine(_bootstrap.Texts.Table, _noticeKey, _noticeNameKey);
            }

            var bounds = GameKit.Runtime.SafeAreaScreen.GuiRect();
            GUILayout.BeginArea(new Rect(bounds.x + _margin, bounds.y + _margin, _width, bounds.height - (_margin * 2f)));
            GUILayout.Label(text);
            GUILayout.EndArea();

            DrawChoices(bounds);
        }

        // 送り待ちの窓 (MessageWindow) は下に出るので、選択肢は画面の真ん中に出し、問いの台詞を読みながら選べるようにする。
        // 上下と決定のほかにタッチやマウスでも選べるよう、文字でなくボタンで出す。
        private void DrawChoices(Rect bounds)
        {
            var opening = _bootstrap.Opening;
            if (opening == null || !opening.IsChoosing || _bootstrap.Texts == null || _bootstrap.IsHeld)
            {
                return;
            }

            var lines = ChoiceLines(_bootstrap.Texts.Table, opening.Options, opening.Selected);
            var width = Mathf.Min(_choiceWidth, bounds.width - (_margin * 2f));
            var height = (_choiceHeight + _margin) * lines.Count;
            var top = bounds.y + ((bounds.height - height) * 0.5f);
            for (var i = 0; i < lines.Count; i++)
            {
                var rect = new Rect(bounds.x + ((bounds.width - width) * 0.5f), top + ((_choiceHeight + _margin) * i), width, _choiceHeight);
                if (GUI.Button(rect, lines[i]))
                {
                    opening.Choose(i);
                    return;
                }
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
            Notice(key, null);
        }

        // 名前は言語を切り替えても新しい言語で出せるよう、キーのまま持って出すたびに引く。
        private void Notice(string key, string nameKey)
        {
            _noticeKey = key;
            _noticeNameKey = nameKey;
            _noticeUntil = Time.time + NoticeSeconds(_bootstrap.Spec);
        }

        // 調整値を読む前に知らせが来ても出せるよう、無ければ既定の秒数にする。
        public static float NoticeSeconds(MinimalSpec spec)
        {
            return spec != null ? spec.NoticeSeconds : MinimalSpec.DefaultNoticeSeconds;
        }
    }
}

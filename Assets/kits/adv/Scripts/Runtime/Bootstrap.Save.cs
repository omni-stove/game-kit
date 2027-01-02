using System;
using System.Collections.Generic;
using Adv.Core;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Adv.Runtime
{
    public sealed partial class Bootstrap
    {
        // システムメニューで設定の画面を開く行の Id
        public const string SettingsRow = "settings";

        private StorySaveSlotActions _saveActions;
        private SaveMenuModel _saveMenu;

        // システムメニューで設定の行を指しているか。指していない間は SaveMenu の選んだ行を指す。
        private bool _settingsRowSelected;

        // 保存の置き場。Play の Awake は FileSaveStorage を使う。null ならタイトルとセーブの一覧にセーブ・ロードを出さない。
        public StorySaveSlots Saves => SaveMenu.Saves;

        // タイトル・システムメニューと、そこから開いたスロットの一覧
        public SaveMenuModel SaveMenu => _saveMenu ??= new SaveMenuModel(() => CanSave);

        private StorySaveSlotActions SaveActions => _saveActions ??= new StorySaveSlotActions(Log.Tag, this);

        // タイトルの一覧を出している。
        public bool IsAtTitle => SaveMenu.Root == SaveMenuPage.Title;

        // セーブ・ロード・タイトルへ戻るの一覧か、そこから開いたスロットの一覧を出している。
        public bool IsSystemMenuOpen => SaveMenu.Contains(SaveMenuPage.System);

        // 今の進み具合を保存に書けるか。段階を移る途中や、調べた・揺さぶったときの台詞を流している間は書けない。
        public bool CanSave
        {
            get
            {
                if (Saves == null || Progress == null || IsAtTitle || !Progress.IsStarted || Progress.IsFinished || Progress.Current == null)
                {
                    return false;
                }

                return !(Progress.Current is ISaveGuard guard) || guard.CanSave;
            }
        }

        // テストやゲームが自分の置き場 (クラウドやメモリ) を使うときに渡す。
        public void UseSaves(StorySaveSlots saves)
        {
            SaveMenu.Saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _screensDirty = true;
        }

        // 遊んでいる事件を外してタイトルの一覧を出す。既読とバックログは残す。
        public void ShowTitle()
        {
            if (Content == null)
            {
                throw new InvalidOperationException("Begin or Open with the content before showing the title");
            }

            if (Progress != null)
            {
                Unsubscribe(Progress);
            }

            LeaveStage();
            CloseBacklog();
            _stage.HidePortrait();
            SaveMenu.OpenTitle();
            PlayMusic(MusicCue.Menu);
            Debug.Log(Log.Title(), this);
            _screensDirty = true;
            ShowScreens();
        }

        // number は 1 から Saves.SlotCount まで。書けなければ理由をログに出して false を返し、進み具合を変えない。
        public bool Save(int number)
        {
            CaseState state = null;
            var refusal = CanSave ? null : "the case cannot be saved now; save after the current script finishes";
            var saved = SaveActions.Save(Saves, number, refusal, () =>
            {
                state = Progress.Save();
                return (state.ChapterId, CaseSaveJson.ToJson(state, _window.ReadLog));
            });
            if (!saved)
            {
                return false;
            }

            Debug.Log(Log.Saved(number, state.ChapterId, state.StageId), this);
            return true;
        }

        // 保存から事件と既読を戻す。読めないか今の事件に合わなければ理由をログに出して false を返し、遊んでいる事件を変えない。
        public bool Load(int number)
        {
            if (Content == null)
            {
                throw new InvalidOperationException("Begin or Open with the content before loading");
            }

            CaseSave save = null;
            var loaded = SaveActions.Load(Saves, number, slot =>
            {
                save = CaseSaveJson.FromJson(slot.Data);

                // 前の事件を外す前に確かめる。合わない保存で遊んでいる事件を失わないため。
                new CaseProgress(Content).Check(save.State);
            });
            if (!loaded)
            {
                return false;
            }

            _window.ReadLog.Restore(save.ReadLog);
            Play(new CaseProgress(Content), progress => progress.Restore(save.State));
            Debug.Log(Log.Loaded(number, save.State.ChapterId, save.State.StageId), this);

            // 終えた事件の保存は戻しても段階が無いので、タイトルから選び直せるようにする。
            if (Progress.IsFinished)
            {
                ShowTitle();
            }

            return true;
        }

        // 最も新しい保存から続ける。保存が無ければ false を返す。
        public bool Continue()
        {
            var latest = Saves?.Latest();
            return latest != null && Load(latest.Number);
        }

        private void ToggleSystemMenu()
        {
            if (IsAtTitle)
            {
                return;
            }

            if (SaveMenu.CloseFrom(SaveMenuPage.System))
            {
                _settingsRowSelected = false;
                _screensDirty = true;
                return;
            }

            if (Progress == null)
            {
                return;
            }

            if (_window != null)
            {
                _window.Flow.StopSkipping();
            }

            if (SaveMenu.Open(SaveMenuPage.System))
            {
                _settingsRowSelected = false;
                Cue(SoundKeys.Choose);
                _screensDirty = true;
            }
        }

        private void SaveMenuCommand(NovelCommand command)
        {
            switch (command)
            {
                case NovelCommand.Up:
                case NovelCommand.Left:
                    MoveSaveMenu(-1);
                    Cue(SoundKeys.Cursor);
                    break;
                case NovelCommand.Down:
                case NovelCommand.Right:
                    MoveSaveMenu(1);
                    Cue(SoundKeys.Cursor);
                    break;
                case NovelCommand.Cancel:
                    if (SaveMenu.Back() == SaveMenuPage.System)
                    {
                        _settingsRowSelected = false;
                    }

                    break;
                case NovelCommand.Menu:
                    if (IsAtTitle)
                    {
                        SaveMenu.BackToRoot();
                    }
                    else
                    {
                        CloseMenus();
                    }

                    break;
                case NovelCommand.Advance:
                    DecideSaveMenu();
                    break;
            }
        }

        private void DecideSaveMenu()
        {
            if (ShowsSettingsRow && _settingsRowSelected)
            {
                OpenSettings();
                _screensDirty = true;
                return;
            }

            var decision = SaveMenu.Decide();
            switch (decision.Action)
            {
                case SaveMenuAction.Opened:
                    Cue(SoundKeys.Choose);
                    break;
                case SaveMenuAction.Continue:
                    Cue(Continue() ? SoundKeys.Choose : SoundKeys.Wrong);
                    break;
                case SaveMenuAction.NewGame:
                    Cue(SoundKeys.Choose);
                    NewGame();
                    break;
                case SaveMenuAction.ToTitle:
                    Cue(SoundKeys.Choose);
                    ShowTitle();
                    break;
                case SaveMenuAction.Save:
                    if (Save(decision.SlotNumber))
                    {
                        Cue(SoundKeys.Choose);
                        ToggleSystemMenu();
                    }
                    else
                    {
                        Cue(SoundKeys.Wrong);
                    }

                    break;
                case SaveMenuAction.Load:
                    Cue(Load(decision.SlotNumber) ? SoundKeys.Choose : SoundKeys.Wrong);
                    break;
            }

            _screensDirty = true;
        }

        // 設定を開いている間もシステムメニューは閉じずに残し、閉じて戻ったら設定の行を選んだままにする。
        private void OpenSettings()
        {
            if (_settings != null && _settings.Open())
            {
                Cue(SoundKeys.Choose);
                Debug.Log(Log.SettingsOpened(), this);
                return;
            }

            Cue(SoundKeys.Wrong);
            Debug.LogWarning(Log.SettingsNotOpened(), this);
        }

        // SaveMenuModel は設定の行を知らないので、システムメニューのときだけ行の並びに足して見せる。セーブ・ロードの一覧を積む形は変えない。
        private bool ShowsSettingsRow => SaveMenu.Page == SaveMenuPage.System && _settings != null && _settings.IsConfigured;

        // タイトルへ戻るの行はいつも最後にあるので、その前に置く。
        private int SettingsRowIndex => SaveMenu.RowIds.Count - 1;

        private int SaveMenuSelected
        {
            get
            {
                if (!ShowsSettingsRow)
                {
                    return SaveMenu.Selected;
                }

                var at = SettingsRowIndex;
                if (_settingsRowSelected)
                {
                    return at;
                }

                return SaveMenu.Selected < at ? SaveMenu.Selected : SaveMenu.Selected + 1;
            }
        }

        private IReadOnlyList<string> SaveMenuRowIds()
        {
            if (!ShowsSettingsRow)
            {
                return SaveMenu.RowIds;
            }

            var ids = new List<string>(SaveMenu.RowIds);
            ids.Insert(SettingsRowIndex, SettingsRow);
            return ids.AsReadOnly();
        }

        private void MoveSaveMenu(int step)
        {
            if (!ShowsSettingsRow)
            {
                SaveMenu.Move(step);
                return;
            }

            var at = SettingsRowIndex;
            var next = MenuFocus.Move(SaveMenuSelected, step, SaveMenu.RowIds.Count + 1);
            _settingsRowSelected = next == at;
            if (!_settingsRowSelected)
            {
                var target = next < at ? next : next - 1;
                SaveMenu.Move(target - SaveMenu.Selected);
            }
        }

        private void ShowSaveMenu()
        {
            var ids = SaveMenu.RowIds;
            var settingsAt = ShowsSettingsRow ? SettingsRowIndex : -1;
            var rows = new List<ListMenuRow>(ids.Count + 1);
            for (var i = 0; i < ids.Count; i++)
            {
                if (i == settingsAt)
                {
                    rows.Add(new ListMenuRow(_text.Get(_keys.Settings)));
                }

                rows.Add(new ListMenuRow(SaveMenu.RowText(i, _text, _keys.Story, ChapterName)));
            }

            MenuView.Show(ListMenuState.Look(_text, SaveMenuTitleKey(), rows.ToArray(), SaveMenuSelected, detailKey: string.Empty));
        }

        private string SaveMenuTitleKey()
        {
            switch (SaveMenu.Page)
            {
                case SaveMenuPage.Title:
                    return _keys.Title;
                case SaveMenuPage.SaveSlots:
                    return _keys.Save;
                case SaveMenuPage.LoadSlots:
                    return _keys.Load;
                default:
                    return _keys.SystemMenu;
            }
        }

        // 事件を終えた後の保存は章が無いので、クリアした文を出す。内容に無い章は、保存の章の Id をそのまま出す。
        private string ChapterName(string chapterId)
        {
            if (chapterId.Length == 0)
            {
                return _text.Get(_keys.Cleared);
            }

            var chapter = Content.FindChapter(chapterId);
            return chapter != null ? _text.Get(chapter.NameKey) : null;
        }
    }
}

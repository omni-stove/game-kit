using System;
using Adv.Core;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Adv.Runtime
{
    public sealed partial class Bootstrap
    {
        private StorySaveSlotActions _saveActions;
        private SaveMenuModel _saveMenu;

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

                // 前の事件を外す前に、知らせを誰にも渡さない進み具合で戻せるかを確かめる。合わない保存で遊んでいる事件を失わないため。
                new CaseProgress(Content).Restore(save.State);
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
                _sounds.Choose.Play(_audio);
                _screensDirty = true;
            }
        }

        private void SaveMenuCommand(NovelCommand command)
        {
            switch (command)
            {
                case NovelCommand.Up:
                case NovelCommand.Left:
                    SaveMenu.Move(-1);
                    _sounds.Cursor.Play(_audio);
                    break;
                case NovelCommand.Down:
                case NovelCommand.Right:
                    SaveMenu.Move(1);
                    _sounds.Cursor.Play(_audio);
                    break;
                case NovelCommand.Cancel:
                    SaveMenu.Back();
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
            var decision = SaveMenu.Decide();
            switch (decision.Action)
            {
                case SaveMenuAction.Opened:
                    _sounds.Choose.Play(_audio);
                    break;
                case SaveMenuAction.Continue:
                    (Continue() ? _sounds.Choose : _sounds.Wrong).Play(_audio);
                    break;
                case SaveMenuAction.NewGame:
                    _sounds.Choose.Play(_audio);
                    NewGame();
                    break;
                case SaveMenuAction.ToTitle:
                    _sounds.Choose.Play(_audio);
                    ShowTitle();
                    break;
                case SaveMenuAction.Save:
                    if (Save(decision.SlotNumber))
                    {
                        _sounds.Choose.Play(_audio);
                        ToggleSystemMenu();
                    }
                    else
                    {
                        _sounds.Wrong.Play(_audio);
                    }

                    break;
                case SaveMenuAction.Load:
                    (Load(decision.SlotNumber) ? _sounds.Choose : _sounds.Wrong).Play(_audio);
                    break;
            }

            _screensDirty = true;
        }

        private void ShowSaveMenu()
        {
            var ids = SaveMenu.RowIds;
            var rows = new ListMenuRow[ids.Count];
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i] = new ListMenuRow(SaveMenu.RowText(i, _text, _keys.Story, ChapterName));
            }

            MenuView.Show(ListMenuState.Look(_text, SaveMenuTitleKey(), rows, SaveMenu.Selected, detailKey: string.Empty));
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

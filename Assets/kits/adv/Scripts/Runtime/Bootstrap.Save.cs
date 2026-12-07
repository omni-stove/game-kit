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
        private readonly StorySaveSlotList _slots = new StorySaveSlotList();
        private StorySaveSlotActions _saveActions;

        // 保存の置き場。Play の Awake は FileSaveStorage を使う。null ならタイトルとセーブの一覧にセーブ・ロードを出さない。
        public StorySaveSlots Saves { get; private set; }

        private StorySaveSlotActions SaveActions => _saveActions ??= new StorySaveSlotActions(Log.Tag, this);

        // タイトルの一覧を出している。
        public bool IsAtTitle => _menus.Count > 0 && _menus[0].Kind == MenuKind.Title;

        // セーブ・ロード・タイトルへ戻るの一覧か、そこから開いたスロットの一覧を出している。
        public bool IsSystemMenuOpen => SystemFrameIndex() >= 0;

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
            Saves = saves ?? throw new ArgumentNullException(nameof(saves));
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
            _menus.Add(new MenuFrame(MenuKind.Title, MenuIdsOf(MenuKind.Title, string.Empty, -1), string.Empty, -1));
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

            var at = SystemFrameIndex();
            if (at >= 0)
            {
                _menus.RemoveRange(at, _menus.Count - at);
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

            OpenMenu(MenuKind.System);
        }

        private int SystemFrameIndex()
        {
            for (var i = 0; i < _menus.Count; i++)
            {
                if (_menus[i].Kind == MenuKind.System)
                {
                    return i;
                }
            }

            return -1;
        }

        private void DecideSave(MenuFrame frame)
        {
            var number = StorySaveSlotList.NumberOf(frame.Ids[frame.Selected]);
            switch (frame.Kind)
            {
                case MenuKind.SaveSlots:
                    if (Save(number))
                    {
                        _sounds.Choose.Play(_audio);
                        ToggleSystemMenu();
                    }
                    else
                    {
                        _sounds.Wrong.Play(_audio);
                    }

                    break;
                case MenuKind.LoadSlots:
                    if (Load(number))
                    {
                        _sounds.Choose.Play(_audio);
                    }
                    else
                    {
                        _sounds.Wrong.Play(_audio);
                    }

                    break;
            }
        }

        private IReadOnlyList<string> SlotIds(bool onlySaved)
        {
            return _slots.Read(Saves, onlySaved);
        }

        private bool AnySaved()
        {
            return StorySaveSlotList.AnySaved(Saves);
        }

        private string SlotText(string id)
        {
            return _slots.Text(id, _text, _keys.Story, ChapterName);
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

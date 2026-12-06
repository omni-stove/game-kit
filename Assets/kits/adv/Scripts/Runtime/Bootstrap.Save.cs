using System;
using System.Collections.Generic;
using System.IO;
using Adv.Core;
using GameKit.Core;
using UnityEngine;

namespace Adv.Runtime
{
    public sealed partial class Bootstrap
    {
        // スロットの一覧を開いたときに読んだ中身。行を描き直すたびにファイルを読まないよう、開いたときに 1 度だけ読む。
        private IReadOnlyList<StorySaveSlot> _slots = Array.Empty<StorySaveSlot>();

        // 保存の置き場。Play の Awake は FileSaveStorage を使う。null ならタイトルとセーブの一覧にセーブ・ロードを出さない。
        public StorySaveSlots Saves { get; private set; }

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
            if (Saves == null)
            {
                Debug.LogWarning(Log.SaveRefused(number, "no save storage is in use"), this);
                return false;
            }

            if (!Saves.IsValidNumber(number))
            {
                throw new ArgumentOutOfRangeException(nameof(number), number, "number must be one of the save slots");
            }

            if (!CanSave)
            {
                Debug.LogWarning(Log.SaveRefused(number, "the case cannot be saved now; save after the current script finishes"), this);
                return false;
            }

            var state = Progress.Save();
            var data = CaseSaveJson.ToJson(state, _window.ReadLog);
            try
            {
                Saves.Save(number, state.ChapterId, data, DateTime.UtcNow);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError(Log.SaveRefused(number, e.Message), this);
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

            if (Saves == null)
            {
                Debug.LogWarning(Log.LoadRefused(number, "no save storage is in use"), this);
                return false;
            }

            if (!Saves.IsValidNumber(number))
            {
                throw new ArgumentOutOfRangeException(nameof(number), number, "number must be one of the save slots");
            }

            var slot = Saves.Load(number);
            if (!slot.HasSave)
            {
                var reason = slot.Status == StorySaveSlotStatus.Corrupt ? slot.Problem : "the slot is empty";
                Debug.LogWarning(Log.LoadRefused(number, reason), this);
                return false;
            }

            CaseSave save;
            try
            {
                save = CaseSaveJson.FromJson(slot.Data);

                // 前の事件を外す前に、知らせを誰にも渡さない進み具合で戻せるかを確かめる。合わない保存で遊んでいる事件を失わないため。
                new CaseProgress(Content).Restore(save.State);
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                Debug.LogError(Log.LoadRefused(number, e.Message), this);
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
            var number = SlotNumber(frame.Ids[frame.Selected]);
            switch (frame.Kind)
            {
                case MenuKind.SaveSlots:
                    if (Save(number))
                    {
                        Sounds.Play(_audio, _sounds.Choose);
                        ToggleSystemMenu();
                    }
                    else
                    {
                        Sounds.Play(_audio, _sounds.Wrong);
                    }

                    break;
                case MenuKind.LoadSlots:
                    if (Load(number))
                    {
                        Sounds.Play(_audio, _sounds.Choose);
                    }
                    else
                    {
                        Sounds.Play(_audio, _sounds.Wrong);
                    }

                    break;
            }
        }

        private List<string> SlotIds(bool onlySaved)
        {
            var ids = new List<string>();
            _slots = Saves != null ? Saves.LoadAll() : Array.Empty<StorySaveSlot>();
            foreach (var slot in _slots)
            {
                if (!onlySaved || slot.HasSave)
                {
                    ids.Add(slot.Number.ToString(System.Globalization.CultureInfo.InvariantCulture));
                }
            }

            return ids;
        }

        private bool AnySaved()
        {
            if (Saves == null)
            {
                return false;
            }

            foreach (var slot in Saves.LoadAll())
            {
                if (slot.HasSave)
                {
                    return true;
                }
            }

            return false;
        }

        private string SlotText(string id)
        {
            var number = SlotNumber(id);
            StorySaveSlot slot = null;
            foreach (var read in _slots)
            {
                if (read.Number == number)
                {
                    slot = read;
                    break;
                }
            }

            if (slot == null || slot.Status == StorySaveSlotStatus.Empty)
            {
                return _text.Format(_keys.EmptySlot, number);
            }

            if (!slot.HasSave)
            {
                return _text.Format(_keys.BrokenSlot, number);
            }

            var chapter = slot.Header.ChapterId.Length > 0 ? Content.FindChapter(slot.Header.ChapterId) : null;
            var chapterName = slot.Header.ChapterId.Length == 0 ? _text.Get(_keys.Cleared)
                : chapter != null ? _text.Get(chapter.NameKey)
                : slot.Header.ChapterId;
            return _text.Format(_keys.Slot, number, chapterName, slot.Header.SavedAtUtc.ToLocalTime());
        }

        private static int SlotNumber(string id)
        {
            return int.Parse(id, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GameKit.Core;
using Rpg.Core;
using UnityEngine;

namespace Rpg.Runtime
{
    public sealed partial class Adventure
    {
        public const string ContinueRow = "continue";
        public const string LoadRow = "load";
        public const string NewGameRow = "newGame";
        public const string ToTitleRow = "toTitle";

        private readonly List<string> _rowIds = new List<string>();

        // セーブとロードの一覧を開いたときに読んだ中身。行を描き直すたびにファイルを読まないよう、開いたときに 1 度だけ読む。
        private IReadOnlyList<StorySaveSlot> _slots = Array.Empty<StorySaveSlot>();
        private SystemView _view;

        // 保存の置き場。Play の Start は FileSaveStorage を使う。null ならタイトルに続きから・ロードを出さず、セーブの命令は何もせずに続ける。
        public StorySaveSlots Saves { get; private set; }

        public SystemPage Page { get; private set; }

        // 一覧の行ごとの Id。タイトルは continue・load・newGame、全滅とクリアは toTitle、セーブとロードはスロットの番号
        public IReadOnlyList<string> RowIds => _rowIds;

        public int Selected { get; private set; }

        // 見出しの下に添える文のキー。空なら出さない。
        public string MessageKey { get; private set; } = string.Empty;

        public SystemView View
        {
            get
            {
                if (_view == null)
                {
                    _view = _viewPrefab.Instantiate(transform, () => CreateStandIn<StandInSystemView>("System (stand-in)"));
                    _view.Hide();
                }

                return _view;
            }
        }

        // テストやゲームが自分の置き場 (クラウドやメモリ) を使うときに渡す。
        public void UseSaves(StorySaveSlots saves)
        {
            Saves = saves ?? throw new ArgumentNullException(nameof(saves));
            if (Page == SystemPage.Title)
            {
                Open(SystemPage.Title);
            }
        }

        // 遊んでいるゲームの上にタイトルを出す。はじめからか続きからを選ぶまで、フィールドは動かない。
        public void ShowTitle()
        {
            if (!IsReady)
            {
                throw new InvalidOperationException("Begin with the menu before showing the title");
            }

            DropEvent();
            Debug.Log(Log.Title(), this);
            Open(SystemPage.Title);
        }

        public void NewGame()
        {
            if (!IsReady)
            {
                throw new InvalidOperationException("Begin with the menu before starting a game");
            }

            Close();
            Bootstrap.NewGame();
            Debug.Log(Log.NewGame(_game.MapId), this);
        }

        // number は 1 から Saves.SlotCount まで。書けなければ理由をログに出して false を返す。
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

            if (!IsReady)
            {
                Debug.LogWarning(Log.SaveRefused(number, "no game is being played"), this);
                return false;
            }

            var data = GameSaveJson.Write(_game);
            try
            {
                Saves.Save(number, _game.MapId, data, DateTime.UtcNow);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError(Log.SaveRefused(number, e.Message), this);
                return false;
            }

            Debug.Log(Log.Saved(number, _game.MapId, _game.X, _game.Y), this);
            return true;
        }

        // 保存から続ける。読めないか今の内容に合わなければ理由をログに出して false を返し、遊んでいるゲームを変えない。
        public bool Load(int number)
        {
            if (!IsReady)
            {
                throw new InvalidOperationException("Begin with the menu before loading");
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

            try
            {
                Bootstrap.Continue(slot.Data, Saves.SlotName(number));
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                Debug.LogError(Log.LoadRefused(number, e.Message), this);
                return false;
            }

            Close();
            Debug.Log(Log.Loaded(number, _game.MapId, _game.X, _game.Y), this);
            return true;
        }

        // 最も新しい保存から続ける。保存が無いか読めなければ false を返す。
        public bool Continue()
        {
            var latest = Saves?.Latest();
            return latest != null && Load(latest.Number);
        }

        private void Open(SystemPage page)
        {
            var selected = page == Page ? Selected : 0;
            Page = page;
            MessageKey = page == SystemPage.GameOver ? _keys.GameOverMessage : page == SystemPage.Cleared ? _keys.ClearedMessage : string.Empty;
            BuildRows();
            Selected = Mathf.Clamp(selected, 0, Math.Max(0, _rowIds.Count - 1));
            ShowSystem();
        }

        private void Close()
        {
            Page = SystemPage.Closed;
            Selected = 0;
            MessageKey = string.Empty;
            _rowIds.Clear();
            ShowSystem();
        }

        private void BuildRows()
        {
            _rowIds.Clear();
            switch (Page)
            {
                case SystemPage.Title:
                    if (AnySaved())
                    {
                        _rowIds.Add(ContinueRow);
                        _rowIds.Add(LoadRow);
                    }

                    _rowIds.Add(NewGameRow);
                    break;
                case SystemPage.Load:
                case SystemPage.Save:
                    _slots = Saves != null ? Saves.LoadAll() : Array.Empty<StorySaveSlot>();
                    foreach (var slot in _slots)
                    {
                        if (Page == SystemPage.Save || slot.HasSave)
                        {
                            _rowIds.Add(slot.Number.ToString(CultureInfo.InvariantCulture));
                        }
                    }

                    break;
                case SystemPage.GameOver:
                case SystemPage.Cleared:
                    _rowIds.Add(ToTitleRow);
                    break;
            }
        }

        private void SystemCommand(ScreenCommand? command)
        {
            if (!command.HasValue)
            {
                return;
            }

            switch (command.Value)
            {
                case ScreenCommand.Up:
                case ScreenCommand.Down:
                    if (_rowIds.Count > 1)
                    {
                        Selected = Wrap(Selected + (command.Value == ScreenCommand.Up ? -1 : 1), _rowIds.Count);
                        ScreenSounds.Play(_audio, _sounds.Cursor);
                        ShowSystem();
                    }

                    break;
                case ScreenCommand.Confirm:
                    Decide();
                    break;
                case ScreenCommand.Cancel:
                    Back();
                    break;
            }
        }

        private void Decide()
        {
            if (Selected < 0 || Selected >= _rowIds.Count)
            {
                return;
            }

            var id = _rowIds[Selected];
            switch (Page)
            {
                case SystemPage.Title:
                    if (id == ContinueRow)
                    {
                        Feedback(Continue());
                    }
                    else if (id == LoadRow)
                    {
                        ScreenSounds.Play(_audio, _sounds.Confirm);
                        Open(SystemPage.Load);
                    }
                    else
                    {
                        ScreenSounds.Play(_audio, _sounds.Confirm);
                        NewGame();
                    }

                    break;
                case SystemPage.Load:
                    Feedback(Load(SlotNumber(id)));
                    break;
                case SystemPage.Save:
                    if (Save(SlotNumber(id)))
                    {
                        ScreenSounds.Play(_audio, _sounds.Done);
                        Close();
                        EndSaveCommand();
                    }
                    else
                    {
                        Fail();
                    }

                    break;
                case SystemPage.GameOver:
                case SystemPage.Cleared:
                    ScreenSounds.Play(_audio, _sounds.Confirm);
                    ShowTitle();
                    break;
            }
        }

        // セーブを選ばずに閉じたら、イベントは記録せずに続ける。タイトル・全滅・クリアは戻る先が無いので閉じない。
        private void Back()
        {
            switch (Page)
            {
                case SystemPage.Load:
                    ScreenSounds.Play(_audio, _sounds.Cancel);
                    Open(SystemPage.Title);
                    break;
                case SystemPage.Save:
                    ScreenSounds.Play(_audio, _sounds.Cancel);
                    Close();
                    EndSaveCommand();
                    break;
            }
        }

        private void Feedback(bool done)
        {
            if (done)
            {
                ScreenSounds.Play(_audio, _sounds.Confirm);
            }
            else
            {
                Fail();
            }
        }

        private void Fail()
        {
            ScreenSounds.Play(_audio, _sounds.Refuse);
            MessageKey = _keys.SaveFailed;
            ShowSystem();
        }

        private void ShowSystem()
        {
            if (Page == SystemPage.Closed)
            {
                if (_view != null)
                {
                    _view.Hide();
                }

                return;
            }

            var rows = new List<ScreenRow>(_rowIds.Count);
            foreach (var id in _rowIds)
            {
                rows.Add(new ScreenRow(RowText(id)));
            }

            View.Show(new SystemScreenState(Page, _text.Get(TitleKey()), rows, Selected, MessageKey.Length > 0 ? _text.Get(MessageKey) : string.Empty));
        }

        private string TitleKey()
        {
            switch (Page)
            {
                case SystemPage.Load:
                    return _keys.Load;
                case SystemPage.Save:
                    return _keys.Save;
                case SystemPage.GameOver:
                    return _keys.GameOver;
                case SystemPage.Cleared:
                    return _keys.Cleared;
                default:
                    return _keys.Title;
            }
        }

        private string RowText(string id)
        {
            switch (Page)
            {
                case SystemPage.Title:
                    return _text.Get(id == ContinueRow ? _keys.Continue : id == LoadRow ? _keys.Load : _keys.NewGame);
                case SystemPage.Load:
                case SystemPage.Save:
                    return SlotText(SlotNumber(id));
                default:
                    return _text.Get(_keys.ToTitle);
            }
        }

        private string SlotText(int number)
        {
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

            var map = slot.Header.ChapterId.Length > 0 ? Bootstrap.Content.FindMap(slot.Header.ChapterId) : null;
            var mapName = map != null && map.NameKey.Length > 0 ? _text.Get(map.NameKey) : slot.Header.ChapterId;
            return _text.Format(_keys.Slot, number, mapName, slot.Header.SavedAtUtc.ToLocalTime());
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

        private static int SlotNumber(string id)
        {
            return int.Parse(id, NumberStyles.None, CultureInfo.InvariantCulture);
        }
    }
}

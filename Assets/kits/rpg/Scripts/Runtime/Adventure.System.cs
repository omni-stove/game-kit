using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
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

        // 仮の画面の置き場所と大きさ
        public const float SystemTopFraction = 0.15f;
        public const int SystemDrawDepth = -10;
        public const int SystemTitleFontSize = 28;
        public const float SystemTitleHeightPixels = 46f;

        private readonly List<string> _rowIds = new List<string>();
        private readonly StorySaveSlotList _slots = new StorySaveSlotList();
        private StorySaveSlotActions _saveActions;
        private ListMenuView _view;

        // 保存の置き場。Play の Start は FileSaveStorage を使う。null ならタイトルに続きから・ロードを出さず、セーブの命令は何もせずに続ける。
        public StorySaveSlots Saves { get; private set; }

        public SystemPage Page { get; private set; }

        private StorySaveSlotActions SaveActions => _saveActions ??= new StorySaveSlotActions(Log.Tag, this);

        // 一覧の行ごとの Id。タイトルは continue・load・newGame、全滅とクリアは toTitle、セーブとロードはスロットの番号
        public IReadOnlyList<string> RowIds => _rowIds;

        public int Selected { get; private set; }

        // 見出しの下に添える文のキー。空なら出さない。
        public string MessageKey { get; private set; } = string.Empty;

        // タイトル・セーブとロードの一覧・全滅・クリアの画面
        public ListMenuView View
        {
            get
            {
                if (_view == null)
                {
                    _view = StandIns.CreateOrPrefab<ListMenuView, StandInListMenuView>(_viewPrefab, transform, "System (stand-in)");
                    if (_view is StandInListMenuView standIn)
                    {
                        CoverWith(standIn);
                    }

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
            if (!SaveActions.Save(Saves, number, IsReady ? null : "no game is being played", () => (_game.MapId, GameSaveJson.Write(_game))))
            {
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

            if (!SaveActions.Load(Saves, number, slot => Bootstrap.Continue(slot.Data, Saves.SlotName(number))))
            {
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
                    if (StorySaveSlotList.AnySaved(Saves))
                    {
                        _rowIds.Add(ContinueRow);
                        _rowIds.Add(LoadRow);
                    }

                    _rowIds.Add(NewGameRow);
                    break;
                case SystemPage.Load:
                case SystemPage.Save:
                    _rowIds.AddRange(_slots.Read(Saves, Page == SystemPage.Load));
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
                        Selected = MenuFocus.Move(Selected, command.Value == ScreenCommand.Up ? -1 : 1, _rowIds.Count);
                        _sounds.Cursor.Play(_audio);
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
                        _sounds.Confirm.Play(_audio);
                        Open(SystemPage.Load);
                    }
                    else
                    {
                        _sounds.Confirm.Play(_audio);
                        NewGame();
                    }

                    break;
                case SystemPage.Load:
                    Feedback(Load(StorySaveSlotList.NumberOf(id)));
                    break;
                case SystemPage.Save:
                    if (Save(StorySaveSlotList.NumberOf(id)))
                    {
                        _sounds.Done.Play(_audio);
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
                    _sounds.Confirm.Play(_audio);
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
                    _sounds.Cancel.Play(_audio);
                    Open(SystemPage.Title);
                    break;
                case SystemPage.Save:
                    _sounds.Cancel.Play(_audio);
                    Close();
                    EndSaveCommand();
                    break;
            }
        }

        private void Feedback(bool done)
        {
            if (done)
            {
                _sounds.Confirm.Play(_audio);
            }
            else
            {
                Fail();
            }
        }

        private void Fail()
        {
            _sounds.Refuse.Play(_audio);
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

            var rows = new ListMenuRow[_rowIds.Count];
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i] = new ListMenuRow(RowText(_rowIds[i]));
            }

            View.Show(ListMenuState.Look(_text, TitleKey(), rows, Selected, MessageKey));
        }

        // フィールド・戦闘・メニューの画面を止めて覆うので、後ろを暗くし、それらより手前に描いて、見出しを大きく出す。
        private static void CoverWith(StandInListMenuView view)
        {
            view.Covers = true;
            view.TopFraction = SystemTopFraction;
            view.DrawDepth = SystemDrawDepth;
            view.Drawer.CenterTitle = true;
            view.Drawer.TitleFontSize = SystemTitleFontSize;
            view.Drawer.TitleHeightPixels = SystemTitleHeightPixels;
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
                    return _slots.Text(id, _text, _keys.Story, MapName);
                default:
                    return _text.Get(_keys.ToTitle);
            }
        }

        // 名前の無いマップと内容に無いマップは、保存のマップの Id をそのまま出す。
        private string MapName(string mapId)
        {
            var map = mapId.Length > 0 ? Bootstrap.Content.FindMap(mapId) : null;
            return map != null && map.NameKey.Length > 0 ? _text.Get(map.NameKey) : null;
        }
    }
}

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
        public const string ContinueRow = SaveMenuModel.ContinueRow;
        public const string LoadRow = SaveMenuModel.LoadRow;
        public const string NewGameRow = SaveMenuModel.NewGameRow;
        public const string ToTitleRow = SaveMenuModel.ToTitleRow;

        public const float SystemTopFraction = 0.15f;
        public const int SystemDrawDepth = -10;
        public const int SystemTitleFontSize = 28;
        public const float SystemTitleHeightPixels = 46f;

        // フィールドの中からはセーブのイベントがスロットの一覧を直に開くので、システムメニューは使わない。
        private readonly SaveMenuModel _systemMenu = new SaveMenuModel();
        private StorySaveSlotActions _saveActions;
        private ListMenuView _view;

        private SystemPage _ending = SystemPage.GameOver;

        // null を許すのは、保存の置き場を持たないゲームでもタイトルとセーブの命令で止まらずに進めるため。
        public StorySaveSlots Saves => _systemMenu.Saves;

        public SaveMenuModel SystemMenu => _systemMenu;

        public SystemPage Page => PageOf(_systemMenu.Page);

        private StorySaveSlotActions SaveActions => _saveActions ??= new StorySaveSlotActions(Log.Tag, this);

        public IReadOnlyList<string> RowIds => _systemMenu.RowIds;

        public int Selected => _systemMenu.IsOpen ? _systemMenu.Selected : 0;

        public string MessageKey { get; private set; } = string.Empty;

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

        public void UseSaves(StorySaveSlots saves)
        {
            _systemMenu.Saves = saves ?? throw new ArgumentNullException(nameof(saves));
            if (Page == SystemPage.Title)
            {
                MessageKey = string.Empty;
                _systemMenu.Refresh();
                ShowSystem();
            }
        }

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

        public bool Save(int number)
        {
            if (!SaveActions.Save(Saves, number, IsReady ? null : "no game is being played", () => (_game.MapId, GameSaveJson.Write(_game))))
            {
                return false;
            }

            Debug.Log(Log.Saved(number, _game.MapId, _game.X, _game.Y), this);
            return true;
        }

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

        public bool Continue()
        {
            var latest = Saves?.Latest();
            return latest != null && Load(latest.Number);
        }

        // ロードの一覧はタイトルの上にだけ SaveMenuModel.Decide が開くので、ここでは開かない。
        private void Open(SystemPage page)
        {
            switch (page)
            {
                case SystemPage.Title:
                    _systemMenu.OpenTitle();
                    break;
                case SystemPage.Save:
                    _systemMenu.Close();
                    _systemMenu.Open(SaveMenuPage.SaveSlots);
                    break;
                case SystemPage.GameOver:
                case SystemPage.Cleared:
                    _ending = page;
                    _systemMenu.OpenEnding();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(page), page, "only the title, the save slots and the endings are opened directly");
            }

            MessageKey = page == SystemPage.GameOver ? _keys.GameOverMessage : page == SystemPage.Cleared ? _keys.ClearedMessage : string.Empty;
            PlayPageMusic(page);
            ShowSystem();
        }

        // セーブの一覧はフィールドのイベントから開き、閉じればそのマップへ戻るので、マップの曲のままにする。
        private void PlayPageMusic(SystemPage page)
        {
            switch (page)
            {
                case SystemPage.Title:
                    Bootstrap.PlayMusic(MusicCue.Menu);
                    break;
                case SystemPage.GameOver:
                    Bootstrap.PlayMusic(MusicCue.Defeat);
                    break;
                case SystemPage.Cleared:
                    Bootstrap.PlayMusic(MusicCue.MatchEnd);
                    break;
            }
        }

        private void Close()
        {
            _systemMenu.Close();
            MessageKey = string.Empty;
            ShowSystem();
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
                    if (RowIds.Count > 1)
                    {
                        _systemMenu.Move(command.Value == ScreenCommand.Up ? -1 : 1);
                        PlaySound(SoundKeys.Cursor);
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
            var decision = _systemMenu.Decide();
            switch (decision.Action)
            {
                case SaveMenuAction.Continue:
                    Feedback(Continue());
                    break;
                case SaveMenuAction.Opened:
                    PlaySound(SoundKeys.Confirm);
                    MessageKey = string.Empty;
                    ShowSystem();
                    break;
                case SaveMenuAction.NewGame:
                    PlaySound(SoundKeys.Confirm);
                    NewGame();
                    break;
                case SaveMenuAction.Load:
                    Feedback(Load(decision.SlotNumber));
                    break;
                case SaveMenuAction.Save:
                    if (Save(decision.SlotNumber))
                    {
                        PlaySound(SoundKeys.Done);
                        Close();
                        EndSaveCommand();
                    }
                    else
                    {
                        Fail();
                    }

                    break;
                case SaveMenuAction.ToTitle:
                    PlaySound(SoundKeys.Confirm);
                    ShowTitle();
                    break;
            }
        }

        // セーブを選ばずに閉じたら、イベントは記録せずに続ける。タイトル・全滅・クリアは戻る先が無いので閉じない。
        private void Back()
        {
            switch (_systemMenu.Back())
            {
                case SaveMenuPage.LoadSlots:
                    PlaySound(SoundKeys.Cancel);
                    MessageKey = string.Empty;
                    ShowSystem();
                    break;
                case SaveMenuPage.SaveSlots:
                    PlaySound(SoundKeys.Cancel);
                    Close();
                    EndSaveCommand();
                    break;
            }
        }

        private void Feedback(bool done)
        {
            if (done)
            {
                PlaySound(SoundKeys.Confirm);
            }
            else
            {
                Fail();
            }
        }

        private void Fail()
        {
            PlaySound(SoundKeys.Refuse);
            MessageKey = _keys.SaveFailed;
            ShowSystem();
        }

        private void ShowSystem()
        {
            if (!_systemMenu.IsOpen)
            {
                if (_view != null)
                {
                    _view.Hide();
                }

                return;
            }

            var rows = new ListMenuRow[RowIds.Count];
            var keys = _keys.Story;
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i] = new ListMenuRow(_systemMenu.RowText(i, _text, keys, MapName));
            }

            View.Show(ListMenuState.Look(_text, TitleKey(), rows, Selected, MessageKey));
        }

        private SystemPage PageOf(SaveMenuPage? page)
        {
            switch (page)
            {
                case SaveMenuPage.Title:
                    return SystemPage.Title;
                case SaveMenuPage.LoadSlots:
                    return SystemPage.Load;
                case SaveMenuPage.SaveSlots:
                    return SystemPage.Save;
                case SaveMenuPage.Ending:
                    return _ending;
                default:
                    return SystemPage.Closed;
            }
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

        // 名前の無いマップと内容に無いマップで空欄にせず保存のマップの Id を出すのは、どこで保存したかをスロットの間で見分けられるようにするため。
        private string MapName(string mapId)
        {
            var map = mapId.Length > 0 ? Bootstrap.Content.FindMap(mapId) : null;
            return map != null && map.NameKey.Length > 0 ? _text.Get(map.NameKey) : null;
        }
    }
}

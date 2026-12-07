using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // タイトル・システムメニュー・セーブとロードのスロット・終わりの一覧を、開いた順に積んで持つ。
    // 行を並べ、選んだ行を決めてスロットの一覧を開くところまでを受け持ち、続きから・セーブ・ロードなどの実際の働きは Decide の結果で呼び手に任せる。
    public sealed class SaveMenuModel
    {
        public const string ContinueRow = "continue";
        public const string NewGameRow = "newGame";
        public const string SaveRow = "save";
        public const string LoadRow = "load";
        public const string ToTitleRow = "toTitle";

        private readonly List<Frame> _frames = new List<Frame>();
        private readonly Func<bool> _canSave;

        // canSave はシステムメニューにセーブの行を出すかを返す。null ならセーブの行を出さない。
        public SaveMenuModel(Func<bool> canSave = null)
        {
            _canSave = canSave;
        }

        // 保存の置き場。null ならタイトルとシステムメニューに続きから・ロードを出さず、スロットの一覧は開かない。
        public StorySaveSlots Saves { get; set; }

        public bool IsOpen => _frames.Count > 0;

        // 積んでいる一覧の数
        public int Depth => _frames.Count;

        // 一番手前の一覧。開いていなければ null
        public SaveMenuPage? Page => IsOpen ? Top.Page : (SaveMenuPage?)null;

        // 一番奥の一覧。開いていなければ null
        public SaveMenuPage? Root => IsOpen ? _frames[0].Page : (SaveMenuPage?)null;

        // 一番手前の一覧の行の Id。タイトルは continue・load・newGame、システムメニューは save・load・toTitle、終わりは toTitle、スロットはその番号
        public IReadOnlyList<string> RowIds => IsOpen ? Top.Ids.AsReadOnly() : (IReadOnlyList<string>)Array.Empty<string>();

        // 開いていなければ MenuFocus.None
        public int Selected => IsOpen ? Top.Selected : MenuFocus.None;

        private Frame Top => _frames[_frames.Count - 1];

        public static bool IsSlotPage(SaveMenuPage page)
        {
            return page == SaveMenuPage.SaveSlots || page == SaveMenuPage.LoadSlots;
        }

        public bool Contains(SaveMenuPage page)
        {
            return IndexOf(page) >= 0;
        }

        // 積んでいた一覧を閉じてタイトルだけにする。
        public void OpenTitle()
        {
            _frames.Clear();
            Push(SaveMenuPage.Title);
        }

        // 積んでいた一覧を閉じて、タイトルへ戻るだけの一覧にする。
        public void OpenEnding()
        {
            _frames.Clear();
            Push(SaveMenuPage.Ending);
        }

        // 今の一覧の上に page を開く。行が 1 つも無ければ開かずに false を返す。
        public bool Open(SaveMenuPage page)
        {
            var ids = RowsOf(page, out var slots);
            if (ids.Count == 0)
            {
                return false;
            }

            _frames.Add(new Frame(page, ids, slots));
            return true;
        }

        public void Close()
        {
            _frames.Clear();
        }

        // page とその上に開いた一覧を閉じる。page を開いていなければ false を返す。
        public bool CloseFrom(SaveMenuPage page)
        {
            var at = IndexOf(page);
            if (at < 0)
            {
                return false;
            }

            _frames.RemoveRange(at, _frames.Count - at);
            return true;
        }

        // 一番奥の一覧の上に開いた一覧を閉じる。
        public void BackToRoot()
        {
            if (_frames.Count > 1)
            {
                _frames.RemoveRange(1, _frames.Count - 1);
            }
        }

        // 端で止めずに反対の端へ回す。行が無ければ false を返す。
        public bool Move(int step)
        {
            if (!IsOpen || Top.Ids.Count == 0)
            {
                return false;
            }

            Top.Selected = MenuFocus.Move(Top.Selected, step, Top.Ids.Count);
            return true;
        }

        // ロードやセーブの行なら、その一覧を上に開いて Opened を返す。ほかは呼び手がすることを返す。
        public SaveMenuDecision Decide()
        {
            if (!IsOpen)
            {
                return new SaveMenuDecision(SaveMenuAction.None);
            }

            var top = Top;
            if (top.Selected < 0 || top.Selected >= top.Ids.Count)
            {
                return new SaveMenuDecision(SaveMenuAction.None);
            }

            var id = top.Ids[top.Selected];
            switch (top.Page)
            {
                case SaveMenuPage.SaveSlots:
                    return new SaveMenuDecision(SaveMenuAction.Save, StorySaveSlotList.NumberOf(id));
                case SaveMenuPage.LoadSlots:
                    return new SaveMenuDecision(SaveMenuAction.Load, StorySaveSlotList.NumberOf(id));
            }

            switch (id)
            {
                case ContinueRow:
                    return new SaveMenuDecision(SaveMenuAction.Continue);
                case NewGameRow:
                    return new SaveMenuDecision(SaveMenuAction.NewGame);
                case SaveRow:
                    return new SaveMenuDecision(Open(SaveMenuPage.SaveSlots) ? SaveMenuAction.Opened : SaveMenuAction.None);
                case LoadRow:
                    return new SaveMenuDecision(Open(SaveMenuPage.LoadSlots) ? SaveMenuAction.Opened : SaveMenuAction.None);
                default:
                    return new SaveMenuDecision(SaveMenuAction.ToTitle);
            }
        }

        // 一番手前の一覧を閉じて、閉じた一覧を返す。タイトルと終わりの一覧は戻る先が無いので閉じず、null を返す。
        public SaveMenuPage? Back()
        {
            if (!IsOpen)
            {
                return null;
            }

            var page = Top.Page;
            if (page == SaveMenuPage.Title || page == SaveMenuPage.Ending)
            {
                return null;
            }

            _frames.RemoveAt(_frames.Count - 1);
            return page;
        }

        // 一番手前の一覧の行を、置き場とセーブできるかを読み直して並べ直す。指していた番号は行の数に収める。
        public void Refresh()
        {
            if (!IsOpen)
            {
                return;
            }

            var top = Top;
            var selected = top.Selected;
            _frames[_frames.Count - 1] = new Frame(top.Page, RowsOf(top.Page, out var slots), slots);
            Top.Selected = Top.Ids.Count == 0 ? MenuFocus.None : Math.Min(Math.Max(selected, 0), Top.Ids.Count - 1);
        }

        // chapterName は保存の ChapterId から出す名前を返し、null を返せば ChapterId をそのまま出す。
        public string RowText(int index, TextLookup text, StorySaveKeySet keys, Func<string, string> chapterName)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (keys == null)
            {
                throw new ArgumentNullException(nameof(keys));
            }

            if (!IsOpen || index < 0 || index >= Top.Ids.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "index must be one of the rows of the open page");
            }

            var top = Top;
            var id = top.Ids[index];
            if (top.Slots != null)
            {
                return top.Slots.Text(id, text, keys, chapterName ?? (_ => null));
            }

            return text.Get(RowKey(id, keys));
        }

        public static string RowKey(string id, StorySaveKeySet keys)
        {
            if (keys == null)
            {
                throw new ArgumentNullException(nameof(keys));
            }

            switch (id)
            {
                case ContinueRow:
                    return keys.Continue;
                case NewGameRow:
                    return keys.NewGame;
                case SaveRow:
                    return keys.Save;
                case LoadRow:
                    return keys.Load;
                case ToTitleRow:
                    return keys.ToTitle;
                default:
                    throw new ArgumentException("'" + id + "' is not a row of the title or the system menu", nameof(id));
            }
        }

        private void Push(SaveMenuPage page)
        {
            _frames.Add(new Frame(page, RowsOf(page, out var slots), slots));
        }

        private int IndexOf(SaveMenuPage page)
        {
            for (var i = 0; i < _frames.Count; i++)
            {
                if (_frames[i].Page == page)
                {
                    return i;
                }
            }

            return -1;
        }

        private List<string> RowsOf(SaveMenuPage page, out StorySaveSlotList slots)
        {
            slots = null;
            var ids = new List<string>();
            switch (page)
            {
                case SaveMenuPage.Title:
                    if (StorySaveSlotList.AnySaved(Saves))
                    {
                        ids.Add(ContinueRow);
                        ids.Add(LoadRow);
                    }

                    ids.Add(NewGameRow);
                    break;
                case SaveMenuPage.System:
                    if (Saves != null && _canSave != null && _canSave())
                    {
                        ids.Add(SaveRow);
                    }

                    if (StorySaveSlotList.AnySaved(Saves))
                    {
                        ids.Add(LoadRow);
                    }

                    ids.Add(ToTitleRow);
                    break;
                case SaveMenuPage.SaveSlots:
                case SaveMenuPage.LoadSlots:
                    // 一覧ごとに読み直すのは、行を描き直すたびに置き場を読まず、開いたときの中身から文を作るため。
                    slots = new StorySaveSlotList();
                    ids.AddRange(slots.Read(Saves, page == SaveMenuPage.LoadSlots));
                    break;
                case SaveMenuPage.Ending:
                    ids.Add(ToTitleRow);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(page), page, "unknown save menu page");
            }

            return ids;
        }

        private sealed class Frame
        {
            public Frame(SaveMenuPage page, List<string> ids, StorySaveSlotList slots)
            {
                Page = page;
                Ids = ids;
                Slots = slots;
            }

            public SaveMenuPage Page { get; }

            public List<string> Ids { get; }

            // スロットの一覧だけが持つ。
            public StorySaveSlotList Slots { get; }

            public int Selected { get; set; }
        }
    }
}

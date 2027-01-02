using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 開いている画面を Id で積む。入力を受けるのはいちばん上の画面だけにし、下の画面を見せるかは積んだ画面ごとに決める。
    // 画面の中身 (見た目・文・行) は持たない。どの画面を出し入れするかは Changed を受けたゲームの側が決める。
#pragma warning disable CA1711 // 積み戻しそのものを表す名前で、System.Collections.Stack の派生ではない
    public sealed class ScreenStack
#pragma warning restore CA1711
    {
        private readonly List<ScreenStackEntry> _entries = new List<ScreenStackEntry>();

        public event Action<ScreenStackChange> Changed;

        public int Count => _entries.Count;

        public bool IsEmpty => _entries.Count == 0;

        // 下から順に並べる。
        public IReadOnlyList<ScreenStackEntry> Entries => _entries.AsReadOnly();

        // いちばん上の画面。何も開いていなければ null
        public ScreenStackEntry Top => _entries.Count > 0 ? _entries[_entries.Count - 1] : null;

        public string TopId => Top?.ScreenId;

        // 同じ Id の画面は 1 枚しか積めない。2 枚あると、どちらが入力を受けてどちらを見せるかが Id で決まらなくなるため。
        public ScreenStackEntry Push(string screenId, bool showsBelow = false, int selected = 0)
        {
            var id = SpecLists.Id(screenId, nameof(screenId));
            RequireClosed(id);
            var entry = new ScreenStackEntry(id, showsBelow, selected);
            _entries.Add(entry);
            Raise(ScreenStackChangeKind.Push, Array.Empty<ScreenStackEntry>(), null);
            return entry;
        }

        // いちばん上の画面を閉じる。何も開いていなければ false を返す。下の画面で選んでいた位置は Top.Selected で引ける。
        public bool Back()
        {
            if (_entries.Count == 0)
            {
                return false;
            }

            var closed = _entries[_entries.Count - 1];
            _entries.RemoveAt(_entries.Count - 1);
            Raise(ScreenStackChangeKind.Back, new[] { closed }, null);
            return true;
        }

        // いちばん上の画面を閉じて、別の画面を同じ高さに積む。下の画面の選んでいた位置は変えない。何も開いていなければ積むだけにする。
        public ScreenStackEntry Replace(string screenId, bool showsBelow = false, int selected = 0)
        {
            var id = SpecLists.Id(screenId, nameof(screenId));
            var top = Top;
            if (top == null || !string.Equals(top.ScreenId, id, StringComparison.Ordinal))
            {
                RequireClosed(id);
            }

            var closed = Array.Empty<ScreenStackEntry>();
            if (top != null)
            {
                closed = new[] { top };
                _entries.RemoveAt(_entries.Count - 1);
            }

            var entry = new ScreenStackEntry(id, showsBelow, selected);
            _entries.Add(entry);
            Raise(ScreenStackChangeKind.Replace, closed, null);
            return entry;
        }

        // 開いている画面をすべて閉じる。何も開いていなければ false を返す。
        public bool CloseAll()
        {
            if (_entries.Count == 0)
            {
                return false;
            }

            Raise(ScreenStackChangeKind.CloseAll, TakeAll(), null);
            return true;
        }

        // 画面をすべて閉じてシーンを移る・ゲームを終える。行き先は受け取ったまま Changed で渡し、移り方はゲームが MenuTransition の通りに決める。
        public void Leave(MenuTransition transition)
        {
            if (transition == null)
            {
                throw new ArgumentNullException(nameof(transition));
            }

            Raise(ScreenStackChangeKind.Leave, TakeAll(), transition);
        }

        // いちばん上の画面で選んでいる位置を覚える。何も開いていなければ false を返す。
        public bool Select(int selected)
        {
            var top = Top;
            if (top == null)
            {
                return false;
            }

            top.Selected = selected;
            return true;
        }

        public bool Contains(string screenId)
        {
            return IndexOf(screenId) >= 0;
        }

        // 入力を渡してよいのは、いちばん上の画面だけ。
        public bool Accepts(string screenId)
        {
            var top = Top;
            return top != null && string.Equals(top.ScreenId, SpecGuard.ReferenceId(screenId), StringComparison.Ordinal);
        }

        // 積んでいて、その上の画面がどれも下を見せたままにするなら見せる。
        public bool IsVisible(string screenId)
        {
            var index = IndexOf(screenId);
            if (index < 0)
            {
                return false;
            }

            for (var i = index + 1; i < _entries.Count; i++)
            {
                if (!_entries[i].ShowsBelow)
                {
                    return false;
                }
            }

            return true;
        }

        // 積んでいなければ MenuFocus.None を返す。
        public int SelectedOf(string screenId)
        {
            var index = IndexOf(screenId);
            return index >= 0 ? _entries[index].Selected : MenuFocus.None;
        }

        private int IndexOf(string screenId)
        {
            var id = SpecGuard.ReferenceId(screenId);
            if (id.Length == 0)
            {
                return -1;
            }

            for (var i = _entries.Count - 1; i >= 0; i--)
            {
                if (string.Equals(_entries[i].ScreenId, id, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        private void RequireClosed(string id)
        {
            if (IndexOf(id) >= 0)
            {
                throw new InvalidOperationException("screen '" + id + "' is already open");
            }
        }

        private ScreenStackEntry[] TakeAll()
        {
            var closed = new ScreenStackEntry[_entries.Count];
            for (var i = 0; i < closed.Length; i++)
            {
                closed[i] = _entries[_entries.Count - 1 - i];
            }

            _entries.Clear();
            return closed;
        }

        private void Raise(ScreenStackChangeKind kind, IReadOnlyList<ScreenStackEntry> closed, MenuTransition transition)
        {
            Changed?.Invoke(new ScreenStackChange(kind, closed, Top, transition));
        }
    }
}

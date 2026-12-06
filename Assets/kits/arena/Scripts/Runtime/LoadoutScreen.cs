using System;
using System.Collections.Generic;
using Arena.Core;
using GameKit.Core;
using UnityEngine;

namespace Arena.Runtime
{
    // ArenaSignals.Loadout を購読する仮の組み替え画面。ゲームが自分の画面を作るまでの代わりで、同じ signal を購読すれば差し替えられる。
    // uGUI にしないのは、Canvas も EventSystem も無い空のシーンに置くだけで読めるようにするため。
    // スロットやパーツの名前は文の表から nameKey で引き、表が無ければキーをそのまま見せる。どのキーが足りないか画面で分かるようにするため。
    [DisallowMultipleComponent]
    public sealed class LoadoutScreen : MonoBehaviour
    {
        public const string DefaultSlotKeyPrefix = "arena.slot.";

        public const float WidthFraction = 0.5f;
        public const float TopFraction = 0.2f;
        public const float RowHeightPixels = 40f;
        public const float GapPixels = 8f;
        public const float MarkSizePixels = 10f;

        [SerializeField]
        private string _slotKeyPrefix = DefaultSlotKeyPrefix;

        [SerializeField]
        private KeyCode _previousSlotKey = KeyCode.UpArrow;

        [SerializeField]
        private KeyCode _nextSlotKey = KeyCode.DownArrow;

        [SerializeField]
        private KeyCode _previousPartKey = KeyCode.LeftArrow;

        [SerializeField]
        private KeyCode _nextPartKey = KeyCode.RightArrow;

        [SerializeField]
        private KeyCode _confirmKey = KeyCode.Return;

        [SerializeField]
        private KeyCode _revertKey = KeyCode.Escape;

        private readonly List<Row> _rows = new List<Row>();
        private ITextSource _text;
        private SaveBundle _saves;
        private string _saveSlot = OwnedPartsJson.DefaultSlot;
        private LoadoutEditor _editor;
        private bool _attached;
        private GUIStyle _style;

        public LoadoutEditor Editor => _editor;

        public bool IsVisible => _editor != null;

        public IReadOnlyList<Row> Rows => _rows;

        public string SlotKeyPrefix
        {
            get => _slotKeyPrefix;
            set => _slotKeyPrefix = value ?? string.Empty;
        }

        // saves を渡すと、決めるたびに所持を書く。渡さなければ書かず、保存はゲームが OwnedPartsJson.Save で行う。
        public void Use(ITextSource text, SaveBundle saves = null, string saveSlot = OwnedPartsJson.DefaultSlot)
        {
            _text = text;
            _saves = saves;
            _saveSlot = saveSlot ?? throw new ArgumentNullException(nameof(saveSlot));
            Refresh();
        }

        // EditMode では OnEnable が呼ばれないので、テストはここから購読する。
        public void Attach()
        {
            if (_attached)
            {
                return;
            }

            ArenaSignals.Loadout.Changed += Show;
            _attached = true;
            Show(ArenaSignals.Loadout.Value);
        }

        public void Detach()
        {
            if (!_attached)
            {
                return;
            }

            ArenaSignals.Loadout.Changed -= Show;
            _attached = false;
        }

        public void Show(LoadoutEditor editor)
        {
            _editor = editor;
            Refresh();
        }

        public void MoveSlot(int step)
        {
            if (_editor == null)
            {
                return;
            }

            _editor.MoveSlot(step);
            Publish();
        }

        public bool Cycle(int step)
        {
            if (_editor == null || !_editor.Cycle(step))
            {
                return false;
            }

            Publish();
            return true;
        }

        // 組めない組では何もしない。決めた能力は LocalRobot に出し、試合の側が組み替えの画面を知らずに受け取れるようにする。
        public bool Confirm()
        {
            if (_editor == null || !_editor.CanConfirm)
            {
                return false;
            }

            var stats = _editor.Confirm();
            Save(_editor.Owned);
            ArenaSignals.LocalRobot.Publish(stats);
            Publish();
            return true;
        }

        public void Revert()
        {
            if (_editor == null)
            {
                return;
            }

            _editor.Revert();
            Publish();
        }

        private void OnEnable()
        {
            Attach();
        }

        private void OnDisable()
        {
            Detach();
        }

        private void Publish()
        {
            ArenaSignals.Loadout.Publish(_editor);
        }

        // 書けなくても決めた組は手元に残るので、組み替えを止めずにログで知らせる。保存先の例外の型は実装ごとに違うので絞らない。
        private void Save(OwnedParts owned)
        {
            if (_saves == null)
            {
                return;
            }

            try
            {
                OwnedPartsJson.Save(_saves, owned, _saveSlot);
            }
            catch (Exception e)
            {
                Debug.LogError(Log.SaveFailed(_saveSlot, e.Message));
                Debug.LogException(e);
            }
        }

        private void Refresh()
        {
            _rows.Clear();
            if (_editor == null)
            {
                return;
            }

            foreach (var slot in PartSlots.All)
            {
                var id = _editor.Draft.IdOf(slot);
                var partText = id;
                if (_editor.Catalog.TryFind(id, out var part) && part.NameKey.Length > 0)
                {
                    partText = TextOf(part.NameKey);
                }

                _rows.Add(new Row(
                    slot,
                    TextOf(_slotKeyPrefix + PartSlots.NameOf(slot)),
                    partText,
                    slot == _editor.SelectedSlot,
                    !string.Equals(id, _editor.Owned.Loadout.IdOf(slot), StringComparison.Ordinal),
                    _editor.ChoicesIn(slot).Count));
            }
        }

        private string TextOf(string key)
        {
            return _text == null ? key : _text.Get(key);
        }

        private void OnGUI()
        {
            if (_editor == null)
            {
                return;
            }

            HandleKey(Event.current);

            // GUI.skin は OnGUI の中でしか読めないので、最初に描くときに作る。
            _style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleLeft, wordWrap = true };

            var width = Screen.width * WidthFraction;
            var x = (Screen.width - width) / 2f;
            var y = Screen.height * TopFraction;
            for (var i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                var rect = new Rect(x, y + (i * (RowHeightPixels + GapPixels)), width, RowHeightPixels);
                GUI.Box(rect, row.SlotText + "  " + row.PartText, _style);

                // 印を文字にしないのは、仮の画面にも表示の文言を持たせないため。
                if (row.Selected)
                {
                    GUI.DrawTexture(new Rect(rect.x - MarkSizePixels - GapPixels, rect.center.y - (MarkSizePixels / 2f), MarkSizePixels, MarkSizePixels), Texture2D.whiteTexture);
                }

                if (row.Changed)
                {
                    GUI.DrawTexture(new Rect(rect.xMax + GapPixels, rect.center.y - (MarkSizePixels / 2f), MarkSizePixels, MarkSizePixels), Texture2D.whiteTexture);
                }
            }
        }

        private void HandleKey(Event e)
        {
            if (e == null || e.type != EventType.KeyDown)
            {
                return;
            }

            if (e.keyCode == _previousSlotKey)
            {
                MoveSlot(-1);
            }
            else if (e.keyCode == _nextSlotKey)
            {
                MoveSlot(1);
            }
            else if (e.keyCode == _previousPartKey)
            {
                Cycle(-1);
            }
            else if (e.keyCode == _nextPartKey)
            {
                Cycle(1);
            }
            else if (e.keyCode == _confirmKey)
            {
                Confirm();
            }
            else if (e.keyCode == _revertKey)
            {
                Revert();
            }
            else
            {
                return;
            }

            e.Use();
        }

        public sealed class Row
        {
            public Row(PartSlot slot, string slotText, string partText, bool selected, bool changed, int choiceCount)
            {
                Slot = slot;
                SlotText = slotText;
                PartText = partText;
                Selected = selected;
                Changed = changed;
                ChoiceCount = choiceCount;
            }

            public PartSlot Slot { get; }

            public string SlotText { get; }

            public string PartText { get; }

            public bool Selected { get; }

            public bool Changed { get; }

            public int ChoiceCount { get; }
        }
    }
}

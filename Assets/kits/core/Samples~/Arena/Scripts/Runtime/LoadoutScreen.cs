using System;
using System.Collections.Generic;
using GameKit.Samples.Arena.Core;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace GameKit.Samples.Arena.Runtime
{
    // ArenaSignals.Loadout を購読する仮の組み替え画面。ゲームが自分の画面を作るまでの代わりで、同じ signal を購読すれば差し替えられる。
    // uGUI にしないのは、Canvas も EventSystem も無い空のシーンに置くだけで読めるようにするため。
    // 選んだパーツは Draft にだけ置き、決めたときに Career.Equip で所持へ入れる。途中の組を所持に入れないのは、組み替えをやめても保存してある組と試合に出す組が変わらないようにするため。
    // 枠やパーツの名前は文の表から nameKey で引き、表が無ければキーをそのまま見せる。どのキーが足りないか画面で分かるようにするため。
    [DisallowMultipleComponent]
    public sealed class LoadoutScreen : MonoBehaviour
    {
        // parts.json の枠に nameKey が無いとき、この前置きと枠の id で引く。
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
        private string _saveSlot = HoldingsJson.DefaultSlot;
        private Career _career;
        private Holdings _draft;
        private int _selected;
        private bool _attached;
        private GUIStyle _style;

        public Career Career => _career;

        // 決める前の組。画面を出していなければ null。
        public Holdings Draft => _draft;

        public bool IsVisible => _career != null;

        public IReadOnlyList<Row> Rows => _rows;

        // 選んでいる枠の id。画面を出していなければ null。
        public string SelectedSlotId => _career == null ? null : SlotsOf(_career)[_selected].Id;

        public bool HasChanges => _career != null && !_draft.SameAs(_career.Owned);

        // 試合の途中の Career は所持を替えられないので決められない。
        public bool CanConfirm => _career != null && !_career.IsPlaying;

        public string SlotKeyPrefix
        {
            get => _slotKeyPrefix;
            set => _slotKeyPrefix = value ?? string.Empty;
        }

        // saves を渡すと、決めるたびに所持を書く。渡さなければ書かず、保存はゲームが HoldingsJson.Save で行う。
        public void Use(ITextSource text, SaveBundle saves = null, string saveSlot = HoldingsJson.DefaultSlot)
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

        // 別の Career を受けたら、その所持から組み直す。同じ Career を出し直されたときは、選んでいる途中の組を残す。
        public void Show(Career career)
        {
            // 同じ Career でも、下書きを作った後に報酬などで所持が増減していたら作り直す。古い下書きを決めると増えたパーツが所持から消えるため。
            if (!ReferenceEquals(career, _career) || !SameParts(_draft, career?.Owned))
            {
                _career = career;
                _draft = career?.Owned;
                _selected = 0;
            }

            Refresh();
        }

        // 端で反対の端へ回るのは、枠が少なく、行き止まりで向きを替えさせるより速く届くため。
        public void MoveSlot(int step)
        {
            if (_career == null)
            {
                return;
            }

            _selected = MenuFocus.Move(_selected, step, SlotsOf(_career).Count);
            Refresh();
        }

        // 選んだ枠で選べるパーツを表の並びで回す。替わらなかったら (選べるのが 1 つ以下なら) false。
        public bool Cycle(int step)
        {
            if (_career == null)
            {
                return false;
            }

            var next = _draft.Cycle(_career.Content.Armory, SelectedSlotId, step);
            if (ReferenceEquals(next, _draft))
            {
                return false;
            }

            _draft = next;
            Refresh();
            return true;
        }

        // 決められなければ何もしない。決めた組は LocalRobot に出し、試合の側が組み替えの画面を知らずに受け取れるようにする。
        public bool Confirm()
        {
            if (!CanConfirm)
            {
                return false;
            }

            var career = _career;
            career.Equip(_draft);
            _draft = career.Owned;
            Save(_draft);
            Refresh();
            ArenaSignals.LocalRobot.Publish(career.PlayerBuild);
            return true;
        }

        public void Revert()
        {
            if (_career == null)
            {
                return;
            }

            _draft = _career.Owned;
            Refresh();
        }

        private void OnEnable()
        {
            Attach();
        }

        private void OnDisable()
        {
            Detach();
        }

        // どの枠に着けているかは問わず、持っているパーツの集合が同じか。
        private static bool SameParts(Holdings draft, Holdings owned)
        {
            if (draft == null || owned == null)
            {
                return draft == owned;
            }

            if (draft.Carried.Count + draft.Equipped.Count != owned.Carried.Count + owned.Equipped.Count)
            {
                return false;
            }

            foreach (var id in draft.Carried)
            {
                if (!owned.Owns(id))
                {
                    return false;
                }
            }

            foreach (var entry in draft.Equipped)
            {
                if (!owned.Owns(entry.ItemId))
                {
                    return false;
                }
            }

            return true;
        }

        private static IReadOnlyList<EquipmentSlotSpec> SlotsOf(Career career)
        {
            return career.Content.Armory.Slots;
        }

        // 書けなくても決めた組は手元に残るので、組み替えを止めずにログで知らせる。保存先の例外の型は実装ごとに違うので絞らない。
        private void Save(Holdings owned)
        {
            if (_saves == null)
            {
                return;
            }

            try
            {
                HoldingsJson.Save(_saves, owned, _saveSlot);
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
            if (_career == null)
            {
                return;
            }

            var armory = _career.Content.Armory;
            var owned = _career.Owned;
            var slots = SlotsOf(_career);
            for (var i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                var id = _draft.ItemIn(slot.Id);
                var partText = id ?? string.Empty;
                var part = armory.FindItem(id);
                if (part != null && part.NameKey.Length > 0)
                {
                    partText = TextOf(part.NameKey);
                }

                _rows.Add(new Row(
                    slot.Id,
                    TextOf(slot.NameKey.Length > 0 ? slot.NameKey : _slotKeyPrefix + slot.Id),
                    partText,
                    i == _selected,
                    !string.Equals(id, owned.ItemIn(slot.Id), StringComparison.Ordinal),
                    _draft.ChoicesIn(armory, slot.Id).Count));
            }
        }

        private string TextOf(string key)
        {
            return _text == null ? key : _text.Get(key);
        }

        private int _lastPausedFrame = -1;

        private void LateUpdate()
        {
            // Update で閉じられた場合も拾えるよう、フレームの終わりでなく OnGUI の直前に近い側で覚える。
            if (TimeScaleArbiter.IsPaused)
            {
                _lastPausedFrame = Time.frameCount + 1;
            }
        }

        private void OnGUI()
        {
            if (_career == null)
            {
                return;
            }

            HandleKeyUnlessPaused(Event.current);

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

        // ポーズの画面も同じキーを使うので、開いている間は組み替えに渡さない。
        // メニューは Update で閉じ、OnGUI はその後に走るので、閉じたフレームも止める。
        // OnGUI は Edit Mode のテストから呼べないので、この判定を別にして公開している。
        public void HandleKeyUnlessPaused(Event e)
        {
            if (_career == null || TimeScaleArbiter.IsPaused || _lastPausedFrame == Time.frameCount)
            {
                return;
            }

            HandleKey(e);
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
            public Row(string slotId, string slotText, string partText, bool selected, bool changed, int choiceCount)
            {
                SlotId = slotId;
                SlotText = slotText;
                PartText = partText;
                Selected = selected;
                Changed = changed;
                ChoiceCount = choiceCount;
            }

            public string SlotId { get; }

            public string SlotText { get; }

            // 空の枠は空の文字列。
            public string PartText { get; }

            public bool Selected { get; }

            public bool Changed { get; }

            public int ChoiceCount { get; }
        }
    }
}

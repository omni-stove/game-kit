using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Runtime
{
    // 差し替えの Prefab が空のときだけ使う仮のポーズと設定の画面。uGUI にしないのは、Canvas も EventSystem も無い空のシーンに置くだけで読めるようにするため。
    // 行は StandInListDrawer で描き、増減できる行の右に減らす・増やす印を置く。選んでいる行を文字でなく四角の印で示すのは、仮の部品にも表示の文言を持たせないため。
    [DisallowMultipleComponent]
    public sealed class StandInSettingsMenuView : SettingsMenuView
    {
        public const float WidthFraction = 0.6f;
        public const float PaddingPixels = 16f;
        public const float StepWidthPixels = 32f;
        public const float FillHeightPixels = 3f;
        public const int BaseFontSize = 14;
        public const float TitleFontScale = 1.3f;
        public const float FadeSeconds = 0.15f;
        public const float ShadeAlpha = 0.6f;
        public const float WaitingAlpha = 0.4f;

        // 仮の一覧 (-5) やバックログ (-10) より手前に描き、確認ダイアログ (-20) より奥に描く。
        public const int DrawDepth = -15;

        private const string _decreaseMark = "<";
        private const string _increaseMark = ">";

        private static readonly int[] _directions = { -1, 1 };

        private readonly List<ListMenuRow> _rows = new List<ListMenuRow>();
        private SettingsMenuViewState _state;
        private bool _visible;
        private float _shownAt;
        private int _first;
        private int _followed = -1;
        private Vector2 _lastMouse;
        private bool _tracking;
        private bool _pressed;
        private GUIStyle _waitingStyle;
        private GUIStyle _stepStyle;

        public bool IsVisible => _visible;

        // 最後に Show で受けた物。まだ受けていなければ null
        public SettingsMenuViewState Current => _state;

        public string Title => _state != null ? _state.Title : string.Empty;

        public IReadOnlyList<string> Labels => Pick(row => row.Label);

        public IReadOnlyList<string> Values => Pick(row => row.Value);

        public int Selected => _state != null ? _state.Selected : -1;

        public string Waiting => _state != null ? _state.Waiting : string.Empty;

        // 描いている行のうちいちばん上の番号。行が多くて枠に収まらないときは、選んでいる行が見えるところまでずらす。
        public int FirstVisible => _first;

        public StandInListDrawer Drawer { get; } = new StandInListDrawer { LabelsLeft = true, CenterTitle = true };

        private float Scale => _state != null ? _state.TextScale : 1f;

        private float RowHeight => StandInListDrawer.DefaultRowHeightPixels * Scale;

        private float TitleHeight => StandInListDrawer.DefaultTitleHeightPixels * Scale;

        private float WaitingRoom => _state != null && _state.AwaitingBinding ? RowHeight + Drawer.GapPixels : 0f;

        // 開いてから elapsed 秒の濃さ。動きを減らす設定ではすぐに濃く出す。
        public static float FadeAlpha(float elapsed, bool reduceMotion, float seconds = FadeSeconds)
        {
            if (reduceMotion || !(seconds > 0f))
            {
                return 1f;
            }

            return Mathf.Clamp01(elapsed / seconds);
        }

        public override void Show(SettingsMenuViewState state)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
            if (!_visible)
            {
                _shownAt = Time.unscaledTime;
                _tracking = false;
                _pressed = false;
                _followed = -1;
            }

            if (!state.AcceptsInput)
            {
                _pressed = false;
            }

            _visible = true;
        }

        public override void Hide()
        {
            _visible = false;
            _tracking = false;
            _pressed = false;
        }

        // bounds (OnGUI の座標のセーフエリア) の中に収まる行の数。
        public int VisibleRowCount(Rect bounds)
        {
            if (_state == null || _state.Rows.Count == 0)
            {
                return 0;
            }

            var rowStep = RowHeight + Drawer.GapPixels;
            var room = bounds.height - (PaddingPixels * 2f) - TitleHeight - Drawer.GapPixels - WaitingRoom;
            var fits = Mathf.FloorToInt((room + Drawer.GapPixels) / rowStep);
            return Mathf.Clamp(fits, 1, _state.Rows.Count);
        }

        // セーフエリアの真ん中に置く枠。
        public Rect PanelRect(Rect bounds)
        {
            var width = bounds.width * WidthFraction;
            var visible = VisibleRowCount(bounds);
            var rows = visible > 0 ? (visible * (RowHeight + Drawer.GapPixels)) - Drawer.GapPixels : 0f;
            var height = (PaddingPixels * 2f) + TitleHeight + Drawer.GapPixels + rows + WaitingRoom;
            return new Rect(bounds.x + ((bounds.width - width) / 2f), bounds.y + ((bounds.height - height) / 2f), width, height);
        }

        // row 番の行の枠。描いていない行は幅 0 の枠を返す。
        public Rect RowRect(Rect bounds, int row)
        {
            Follow(bounds);
            var visible = VisibleRowCount(bounds);
            if (row < _first || row >= _first + visible)
            {
                return Rect.zero;
            }

            var panel = PanelRect(bounds);
            var x = panel.x + PaddingPixels + Drawer.MarkSizePixels + Drawer.GapPixels;
            var y = panel.y + PaddingPixels + TitleHeight + Drawer.GapPixels + ((row - _first) * (RowHeight + Drawer.GapPixels));
            return new Rect(x, y, RowsWidth(panel), RowHeight);
        }

        // 増減できる行の減らす (-1)・増やす (1) の印の枠。行の右に並べる。
        public Rect StepRect(Rect bounds, int row, int direction)
        {
            var rect = RowRect(bounds, row);
            if (rect.width <= 0f)
            {
                return Rect.zero;
            }

            var width = StepWidthPixels * Scale;
            var x = rect.xMax + Drawer.GapPixels + (direction > 0 ? width + Drawer.GapPixels : 0f);
            return new Rect(x, rect.y, width, rect.height);
        }

        public bool TryRowAt(Rect bounds, Vector2 point, out int row)
        {
            if (_state != null)
            {
                Follow(bounds);
                var end = Mathf.Min(_state.Rows.Count, _first + VisibleRowCount(bounds));
                for (var i = _first; i < end; i++)
                {
                    if (RowRect(bounds, i).Contains(point))
                    {
                        row = i;
                        return true;
                    }
                }
            }

            row = -1;
            return false;
        }

        public bool TryStepAt(Rect bounds, Vector2 point, out int row, out int direction)
        {
            if (_state != null)
            {
                Follow(bounds);
                var end = Mathf.Min(_state.Rows.Count, _first + VisibleRowCount(bounds));
                for (var i = _first; i < end; i++)
                {
                    if (!_state.Rows[i].CanStep)
                    {
                        continue;
                    }

                    foreach (var candidate in _directions)
                    {
                        if (StepRect(bounds, i, candidate).Contains(point))
                        {
                            row = i;
                            direction = candidate;
                            return true;
                        }
                    }
                }
            }

            row = -1;
            direction = 0;
            return false;
        }

        // ホイールで見える行をずらす。選んでいる行は変えない。
        public bool Scroll(Rect bounds, float delta)
        {
            if (!_visible || _state == null || delta == 0f)
            {
                return false;
            }

            Follow(bounds);
            var before = _first;
            _first = Mathf.Clamp(_first + (delta > 0f ? 1 : -1), 0, Mathf.Max(0, _state.Rows.Count - VisibleRowCount(bounds)));
            return _first != before;
        }

        // OnGUI が受けたマウスとタッチの操作を渡す。描く時のほかに、描かない EditMode のテストからも同じ振る舞いを確かめられるようにする。
        // 押したら true を返し、下の画面へ渡さないよう呼び手が Event を使ったことにする。
        public bool HandlePointer(Rect bounds, EventType type, Vector2 point)
        {
            if (!_visible || _state == null)
            {
                return false;
            }

            switch (type)
            {
                case EventType.MouseMove:
                case EventType.MouseDrag:
                case EventType.Repaint:
                    // 開いた時のカーソルの位置で選びを替えないよう、最初の位置は覚えるだけにする。
                    if (!_tracking)
                    {
                        _tracking = true;
                        _lastMouse = point;
                        return false;
                    }

                    // 止めたままのカーソルが、キーやパッドで動かした選びを毎フレーム戻さないよう、動いたときだけ指したことにする。
                    if (point != _lastMouse)
                    {
                        _lastMouse = point;
                        if (_state.AcceptsInput && TryRowAt(bounds, point, out var pointed) && pointed != _state.Selected)
                        {
                            NotifyPointed(pointed);
                        }
                    }

                    return false;
                case EventType.MouseDown:
                    // 割り当ての入力待ちの間はマウスのボタンも割り当ての候補なので、押しても何もしない。
                    if (!_state.AcceptsInput)
                    {
                        return false;
                    }

                    _pressed = true;
                    return true;
                case EventType.MouseUp:
                    if (!_state.AcceptsInput)
                    {
                        _pressed = false;
                        return false;
                    }

                    // 画面を開いた押し下げの離しで、すぐに決めたり閉じたりしないよう、開いてから押したものだけを受ける。
                    if (!_pressed)
                    {
                        return true;
                    }

                    _pressed = false;
                    if (TryStepAt(bounds, point, out var stepped, out var direction))
                    {
                        NotifyStepped(stepped, direction);
                    }
                    else if (TryRowAt(bounds, point, out var clicked))
                    {
                        NotifyClicked(clicked);
                    }
                    else if (!PanelRect(bounds).Contains(point))
                    {
                        NotifyDismissed();
                    }

                    return true;
                default:
                    return false;
            }
        }

        private float RowsWidth(Rect panel)
        {
            var steps = (StepWidthPixels * Scale * 2f) + (Drawer.GapPixels * 2f);
            return Mathf.Max(0f, panel.width - (PaddingPixels * 2f) - Drawer.MarkSizePixels - Drawer.GapPixels - steps);
        }

        // キーやパッドで選びを動かしたときだけ、選んでいる行が見えるところまでずらす。ホイールでずらした見え方を毎フレーム戻さないため。
        private void Follow(Rect bounds)
        {
            if (_state == null)
            {
                _first = 0;
                return;
            }

            var visible = VisibleRowCount(bounds);
            var selected = _state.Selected;
            if (selected != _followed && selected >= 0 && selected < _state.Rows.Count)
            {
                _followed = selected;
                if (selected < _first)
                {
                    _first = selected;
                }
                else if (selected >= _first + visible)
                {
                    _first = selected - visible + 1;
                }
            }

            _first = Mathf.Clamp(_first, 0, Mathf.Max(0, _state.Rows.Count - visible));
        }

        private IReadOnlyList<string> Pick(Func<SettingsMenuViewRow, string> pick)
        {
            if (_state == null)
            {
                return Array.Empty<string>();
            }

            var picked = new string[_state.Rows.Count];
            for (var i = 0; i < picked.Length; i++)
            {
                picked[i] = pick(_state.Rows[i]);
            }

            return picked;
        }

        private void ApplyScale()
        {
            var scale = Scale;
            Drawer.RowHeightPixels = RowHeight;
            Drawer.TitleHeightPixels = TitleHeight;
            Drawer.RowFontSize = Mathf.RoundToInt(BaseFontSize * scale);
            var titleSize = Mathf.RoundToInt(BaseFontSize * TitleFontScale * scale);
            if (Drawer.TitleFontSize != titleSize)
            {
                Drawer.TitleFontSize = titleSize;
            }

            if (_waitingStyle != null && _waitingStyle.fontSize != Drawer.RowFontSize)
            {
                _waitingStyle = null;
                _stepStyle = null;
            }
        }

        private void OnGUI()
        {
            if (!_visible || _state == null)
            {
                return;
            }

            ApplyScale();

            // GUI.skin は OnGUI の中でしか読めないので、最初に描くときに作る。
            _waitingStyle ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontSize = Drawer.RowFontSize };
            _stepStyle ??= new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, fontSize = Drawer.RowFontSize };

            GUI.depth = DrawDepth;
            var current = Event.current;
            var bounds = SafeAreaScreen.GuiRect();
            if (current.type == EventType.ScrollWheel)
            {
                if (Scroll(bounds, current.delta.y))
                {
                    current.Use();
                }

                return;
            }

            if (HandlePointer(bounds, current.type, current.mousePosition))
            {
                current.Use();
                return;
            }

            if (current.type != EventType.Repaint)
            {
                return;
            }

            var color = GUI.color;
            var alpha = FadeAlpha(Time.unscaledTime - _shownAt, _state.ReduceMotion);

            // 暗くするのは画面いっぱいのまま、枠と行はセーフエリアの内に置く。
            GUI.color = new Color(0f, 0f, 0f, ShadeAlpha * alpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = new Color(color.r, color.g, color.b, color.a * alpha);

            // 既定の箱は半ば透けていて後ろの画面の文と混ざるので、重ねて 2 度描く。
            var panel = PanelRect(bounds);
            GUI.Box(panel, GUIContent.none);
            GUI.Box(panel, GUIContent.none);
            Drawer.DrawTitle(panel.x + PaddingPixels, panel.y + PaddingPixels, panel.width - (PaddingPixels * 2f), _state.Title);

            Follow(bounds);
            var visible = VisibleRowCount(bounds);
            var end = Mathf.Min(_state.Rows.Count, _first + visible);
            _rows.Clear();
            for (var i = _first; i < end; i++)
            {
                _rows.Add(new ListMenuRow(_state.Rows[i].Label, _state.Rows[i].Value, !_state.AwaitingBinding || _state.Rows[i].Awaiting));
            }

            if (_rows.Count > 0)
            {
                var first = RowRect(bounds, _first);
                Drawer.DrawRows(first.x, first.y, first.width, _rows, _state.Selected - _first);
            }

            var rowColor = GUI.color;
            if (!_state.AcceptsInput)
            {
                GUI.color = new Color(rowColor.r, rowColor.g, rowColor.b, rowColor.a * WaitingAlpha);
            }

            for (var i = _first; i < end; i++)
            {
                var row = _state.Rows[i];
                var rect = RowRect(bounds, i);
                if (row.Fill >= 0f)
                {
                    var bar = new Rect(rect.x, rect.yMax - FillHeightPixels, rect.width * Mathf.Clamp01(row.Fill), FillHeightPixels);
                    GUI.DrawTexture(bar, Texture2D.whiteTexture);
                }

                if (row.CanStep)
                {
                    GUI.Box(StepRect(bounds, i, -1), _decreaseMark, _stepStyle);
                    GUI.Box(StepRect(bounds, i, 1), _increaseMark, _stepStyle);
                }
            }

            GUI.color = rowColor;
            if (_state.AwaitingBinding)
            {
                var waiting = new Rect(
                    panel.x + PaddingPixels, panel.yMax - PaddingPixels - RowHeight, panel.width - (PaddingPixels * 2f), RowHeight);
                GUI.Box(waiting, _state.Waiting, _waitingStyle);
            }

            GUI.color = color;
        }
    }
}

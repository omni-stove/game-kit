using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 差し替えの Prefab が空のときだけ使う仮の確認ダイアログ。uGUI にしないのは、Canvas も EventSystem も無い空のシーンに置くだけで読めるようにするため。
    // 選んでいる答えを文字でなく四角の印で示すのは、仮の部品にも表示の文言を持たせないため。
    [DisallowMultipleComponent]
    public sealed class StandInConfirmDialogView : ConfirmDialogView
    {
        public const float WidthFraction = 0.5f;
        public const float PaddingPixels = 16f;
        public const float QuestionHeightPixels = 60f;
        public const float RowHeightPixels = 40f;
        public const float GapPixels = 8f;
        public const float MarkSizePixels = 10f;
        public const float ShadeAlpha = 0.4f;
        public const float WaitingAlpha = 0.5f;

        // 仮の一覧 (-5) やバックログ (-10) より手前に描き、ロードの幕 (-1000) より奥に描く。
        public const int DrawDepth = -20;

        private static readonly ConfirmAnswer[] _answers = { ConfirmAnswer.Yes, ConfirmAnswer.No };

        private ConfirmDialogState _state;
        private bool _visible;
        private Vector2 _lastMouse;
        private bool _tracking;
        private bool _pressed;
        private GUIStyle _questionStyle;
        private GUIStyle _rowStyle;

        public bool IsVisible => _visible;

        // 最後に Show で受けた物。まだ受けていなければ null
        public ConfirmDialogState Current => _state;

        public string Question => _state != null ? _state.Question : string.Empty;

        public string Yes => _state != null ? _state.Yes : string.Empty;

        public string No => _state != null ? _state.No : string.Empty;

        public ConfirmAnswer Selected => _state != null ? _state.Selected : ConfirmAnswer.Yes;

        // セーフエリア (OnGUI の座標) の真ん中に置く枠。
        public static Rect PanelRect(Rect bounds)
        {
            var width = bounds.width * WidthFraction;
            var height = (PaddingPixels * 2f) + QuestionHeightPixels + GapPixels + (RowHeightPixels * 2f) + GapPixels;
            return new Rect(bounds.x + ((bounds.width - width) / 2f), bounds.y + ((bounds.height - height) / 2f), width, height);
        }

        public static Rect QuestionRect(Rect bounds)
        {
            var panel = PanelRect(bounds);
            return new Rect(panel.x + PaddingPixels, panel.y + PaddingPixels, panel.width - (PaddingPixels * 2f), QuestionHeightPixels);
        }

        // はいを上、いいえを下に並べる。印を行の左に描くので、行は枠の左から印の分だけ空ける。
        public static Rect AnswerRect(Rect bounds, ConfirmAnswer answer)
        {
            var question = QuestionRect(bounds);
            var indent = MarkSizePixels + GapPixels;
            var index = answer == ConfirmAnswer.No ? 1 : 0;
            var top = question.yMax + GapPixels + (index * (RowHeightPixels + GapPixels));
            return new Rect(question.x + indent, top, question.width - indent, RowHeightPixels);
        }

        // point (OnGUI の座標) にある答え。どれにも無ければ false を返す。
        public static bool TryAnswerAt(Rect bounds, Vector2 point, out ConfirmAnswer answer)
        {
            foreach (var candidate in _answers)
            {
                if (AnswerRect(bounds, candidate).Contains(point))
                {
                    answer = candidate;
                    return true;
                }
            }

            answer = ConfirmAnswer.Yes;
            return false;
        }

        public override void Show(ConfirmDialogState state)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
            if (!_visible)
            {
                _tracking = false;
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

        // OnGUI が受けたマウスの操作を渡す。描く時のほかに、描かない EditMode のテストからも同じ振る舞いを確かめられるようにする。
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
                    // 開いた時にカーソルが「はい」の上にあっても、取り返しのつかない操作で先に選んだ「いいえ」を替えないよう、最初の位置は覚えるだけにする。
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
                        if (_state.AcceptsInput && TryAnswerAt(bounds, point, out var pointed) && pointed != _state.Selected)
                        {
                            NotifyPointed(pointed);
                        }
                    }

                    return false;
                case EventType.MouseDown:
                    // 上に別の画面が積まれている間は、その画面がクリックできるようイベントを下へ流す。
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

                    // ダイアログを開いた押し下げの離しで、すぐに答えたり閉じたりしないよう、開いてから押したものだけを受ける。
                    if (!_pressed)
                    {
                        return true;
                    }

                    _pressed = false;

                    if (TryAnswerAt(bounds, point, out var clicked))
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

        private void OnGUI()
        {
            if (!_visible || _state == null)
            {
                return;
            }

            // GUI.skin は OnGUI の中でしか読めないので、最初に描くときに作る。
            _questionStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _rowStyle ??= new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, wordWrap = true };

            GUI.depth = DrawDepth;
            var current = Event.current;
            var bounds = SafeAreaScreen.GuiRect();
            if (HandlePointer(bounds, current.type, current.mousePosition))
            {
                current.Use();
                return;
            }

            if (current.type != EventType.Repaint)
            {
                return;
            }

            // 下の画面は見せたまま、操作を受けない所だと分かるよう画面全体を薄く暗くする。
            var color = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, ShadeAlpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = _state.AcceptsInput ? color : new Color(color.r, color.g, color.b, color.a * WaitingAlpha);

            // 既定の箱は半ば透けていて下の画面の文と混ざるので、重ねて 2 度描く。
            var panel = PanelRect(bounds);
            GUI.Box(panel, GUIContent.none);
            GUI.Box(panel, GUIContent.none);
            GUI.Label(QuestionRect(bounds), _state.Question, _questionStyle);
            foreach (var answer in _answers)
            {
                var row = AnswerRect(bounds, answer);
                GUI.Box(row, _state.TextOf(answer), _rowStyle);
                if (answer == _state.Selected)
                {
                    GUI.DrawTexture(
                        new Rect(row.x - MarkSizePixels - GapPixels, row.center.y - (MarkSizePixels / 2f), MarkSizePixels, MarkSizePixels), Texture2D.whiteTexture);
                }
            }

            GUI.color = color;
        }
    }
}

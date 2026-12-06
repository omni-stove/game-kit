using System;
using UnityEngine;

namespace Rpg.Runtime
{
    // 差し替えの Prefab が空のときだけ使う仮のタイトルと一覧。uGUI にしないのは、Canvas も EventSystem も無い空のシーンに置くだけで読めるようにするため。
    // 指している項目を文字でなく四角の印で示すのは、仮の部品にも表示の文言を持たせないため。
    [DisallowMultipleComponent]
    public sealed class StandInSystemView : SystemView
    {
        public const float WidthFraction = 0.5f;
        public const float TopFraction = 0.15f;
        public const float TitleHeightPixels = 40f;
        public const float MessageHeightPixels = 48f;
        public const float RowHeightPixels = 34f;
        public const float GapPixels = 6f;
        public const float MarkSizePixels = 10f;
        public const float ShadeAlpha = 0.6f;
        public const float DisabledAlpha = 0.4f;
        public const int TitleFontSize = 28;

        // フィールド・戦闘・メニューの画面より手前に描く。
        public const int DrawDepth = -10;

        private SystemScreenState _state;
        private bool _visible;
        private GUIStyle _titleStyle;
        private GUIStyle _messageStyle;
        private GUIStyle _rowStyle;

        public bool IsVisible => _visible;

        public SystemScreenState Current => _state;

        public override void Show(SystemScreenState state)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _visible = true;
        }

        public override void Hide()
        {
            _visible = false;
        }

        private void OnGUI()
        {
            if (!_visible || _state == null)
            {
                return;
            }

            // GUI.skin は OnGUI の中でしか読めないので、最初に描くときに作る。
            _titleStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = TitleFontSize, fontStyle = FontStyle.Bold };
            _messageStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _rowStyle ??= new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, wordWrap = true };

            GUI.depth = DrawDepth;
            var color = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, ShadeAlpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = color;

            var width = Screen.width * WidthFraction;
            var x = (Screen.width - width) / 2f;
            var y = Screen.height * TopFraction;
            if (_state.Title.Length > 0)
            {
                GUI.Label(new Rect(x, y, width, TitleHeightPixels), _state.Title, _titleStyle);
                y += TitleHeightPixels + GapPixels;
            }

            if (_state.Message.Length > 0)
            {
                GUI.Label(new Rect(x, y, width, MessageHeightPixels), _state.Message, _messageStyle);
                y += MessageHeightPixels + GapPixels;
            }

            for (var i = 0; i < _state.Rows.Count; i++)
            {
                var entry = _state.Rows[i];
                var row = new Rect(x, y, width, RowHeightPixels);
                if (!entry.Enabled)
                {
                    GUI.color = new Color(color.r, color.g, color.b, DisabledAlpha);
                }

                GUI.Box(row, entry.Value.Length > 0 ? entry.Label + "  " + entry.Value : entry.Label, _rowStyle);
                GUI.color = color;
                if (i == _state.Selected)
                {
                    GUI.DrawTexture(
                        new Rect(row.x - MarkSizePixels - GapPixels, row.center.y - (MarkSizePixels / 2f), MarkSizePixels, MarkSizePixels), Texture2D.whiteTexture);
                }

                y += RowHeightPixels + GapPixels;
            }
        }
    }
}

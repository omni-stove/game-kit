using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Runtime
{
    // 仮の一覧の部品が OnGUI で見出しと行を描く手順。一覧のほかに欄を持つ仮の画面 (能力値を並べるメニューなど) も、一覧の部分はこれで描く。
    // 指している行を文字でなく四角の印で示すのは、仮の部品にも表示の文言を持たせないため。
    public sealed class StandInListDrawer
    {
        public const float DefaultTitleHeightPixels = 28f;
        public const float DefaultRowHeightPixels = 34f;
        public const float DefaultGapPixels = 6f;
        public const float DefaultMarkSizePixels = 10f;
        public const float DefaultDisabledAlpha = 0.4f;

        private int _titleFontSize;
        private int _rowFontSize;
        private bool _centerTitle;
        private GUIStyle _titleStyle;
        private GUIStyle _centeredRowStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _valueStyle;

        public float TitleHeightPixels { get; set; } = DefaultTitleHeightPixels;

        public float RowHeightPixels { get; set; } = DefaultRowHeightPixels;

        public float GapPixels { get; set; } = DefaultGapPixels;

        public float MarkSizePixels { get; set; } = DefaultMarkSizePixels;

        public float DisabledAlpha { get; set; } = DefaultDisabledAlpha;

        // 0 ならスキンの大きさ
        public int TitleFontSize
        {
            get => _titleFontSize;
            set
            {
                _titleFontSize = Mathf.Max(0, value);
                _titleStyle = null;
            }
        }

        // 行の文と添える文の大きさ。0 ならスキンの大きさ
        public int RowFontSize
        {
            get => _rowFontSize;
            set
            {
                var size = Mathf.Max(0, value);
                if (size == _rowFontSize)
                {
                    return;
                }

                _rowFontSize = size;
                _centeredRowStyle = null;
                _labelStyle = null;
                _valueStyle = null;
            }
        }

        // true なら見出しを中央に、false なら左に寄せる。
        public bool CenterTitle
        {
            get => _centerTitle;
            set
            {
                _centerTitle = value;
                _titleStyle = null;
            }
        }

        // true なら行の文を左に、添える文を右に寄せる。false なら両方を続けて行の中央に置く。
        public bool LabelsLeft { get; set; }

        // OnGUI の中で呼ぶ。見出しが空なら何も描かずに y を返し、描いたらその下の y を返す。
        public float DrawTitle(float x, float y, float width, string title)
        {
            if (string.IsNullOrEmpty(title))
            {
                return y;
            }

            // GUI.skin は OnGUI の中でしか読めないので、最初に描くときに作る。
            _titleStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = _titleFontSize,
                alignment = _centerTitle ? TextAnchor.MiddleCenter : GUI.skin.label.alignment,
            };
            GUI.Label(new Rect(x, y, width, TitleHeightPixels), title, _titleStyle);
            return y + TitleHeightPixels;
        }

        // OnGUI の中で呼ぶ。行を上から並べ、指している行の左に印を描いて、最後の行の下の y を返す。
        public float DrawRows(float x, float y, float width, IReadOnlyList<ListMenuRow> rows, int selected)
        {
            if (rows == null)
            {
                return y;
            }

            _centeredRowStyle ??= new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontSize = _rowFontSize };
            _labelStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontSize = _rowFontSize };
            _valueStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontSize = _rowFontSize };

            for (var i = 0; i < rows.Count; i++)
            {
                var entry = rows[i];
                var row = new Rect(x, y, width, RowHeightPixels);
                var color = GUI.color;
                if (!entry.Enabled)
                {
                    GUI.color = new Color(color.r, color.g, color.b, DisabledAlpha);
                }

                if (LabelsLeft)
                {
                    GUI.Box(row, GUIContent.none);
                    var inner = new Rect(row.x + GapPixels, row.y, row.width - (2f * GapPixels), row.height);
                    GUI.Label(inner, entry.Label, _labelStyle);
                    if (entry.Value.Length > 0)
                    {
                        GUI.Label(inner, entry.Value, _valueStyle);
                    }
                }
                else
                {
                    GUI.Box(row, entry.Value.Length > 0 ? entry.Label + "  " + entry.Value : entry.Label, _centeredRowStyle);
                }

                GUI.color = color;
                if (i == selected)
                {
                    GUI.DrawTexture(
                        new Rect(row.x - MarkSizePixels - GapPixels, row.center.y - (MarkSizePixels / 2f), MarkSizePixels, MarkSizePixels), Texture2D.whiteTexture);
                }

                y += RowHeightPixels + GapPixels;
            }

            return y;
        }
    }
}

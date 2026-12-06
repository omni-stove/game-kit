using System;
using System.Collections.Generic;
using UnityEngine;

namespace Adv.Runtime
{
    // 差し替えの Prefab が空のときだけ使う仮の一覧。uGUI にしないのは、Canvas も EventSystem も無い空のシーンに置くだけで読めるようにするため。
    // 指している項目を文字でなく四角の印で示すのは、仮の部品にも表示の文言を持たせないため。
    [DisallowMultipleComponent]
    public sealed class StandInMenuView : MenuView
    {
        public const float WidthFraction = 0.5f;
        public const float TitleHeightPixels = 28f;
        public const float RowHeightPixels = 34f;
        public const float DetailHeightPixels = 60f;
        public const float GapPixels = 6f;
        public const float MarkSizePixels = 10f;
        public const float TopFraction = 0.1f;
        public const int DrawDepth = -5;

        private string _title = string.Empty;
        private string[] _rows = Array.Empty<string>();
        private int _selected;
        private string _detail = string.Empty;
        private bool _visible;
        private GUIStyle _titleStyle;
        private GUIStyle _rowStyle;
        private GUIStyle _detailStyle;

        public bool IsVisible => _visible;

        public string Title => _title;

        public IReadOnlyList<string> Rows => _rows;

        public int Selected => _selected;

        public string Detail => _detail;

        public override void Show(string title, IReadOnlyList<string> rows, int selected, string detail)
        {
            if (rows == null)
            {
                throw new ArgumentNullException(nameof(rows));
            }

            _title = title ?? string.Empty;
            _rows = new string[rows.Count];
            for (var i = 0; i < _rows.Length; i++)
            {
                _rows[i] = rows[i] ?? string.Empty;
            }

            _selected = selected;
            _detail = detail ?? string.Empty;
            _visible = true;
        }

        public override void Hide()
        {
            _visible = false;
        }

        private void OnGUI()
        {
            if (!_visible)
            {
                return;
            }

            // GUI.skin は OnGUI の中でしか読めないので、最初に描くときに作る。
            _titleStyle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            _rowStyle ??= new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _detailStyle ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, wordWrap = true };

            // 調査と対決の画面より手前に描く。
            GUI.depth = DrawDepth;
            var width = Screen.width * WidthFraction;
            var x = (Screen.width - width) / 2f;
            var y = Screen.height * TopFraction;
            if (_title.Length > 0)
            {
                GUI.Label(new Rect(x, y, width, TitleHeightPixels), _title, _titleStyle);
                y += TitleHeightPixels;
            }

            for (var i = 0; i < _rows.Length; i++)
            {
                var row = new Rect(x, y, width, RowHeightPixels);
                GUI.Box(row, _rows[i], _rowStyle);
                if (i == _selected)
                {
                    GUI.DrawTexture(
                        new Rect(row.x - MarkSizePixels - GapPixels, row.center.y - (MarkSizePixels / 2f), MarkSizePixels, MarkSizePixels), Texture2D.whiteTexture);
                }

                y += RowHeightPixels + GapPixels;
            }

            if (_detail.Length > 0)
            {
                GUI.Box(new Rect(x, y, width, DetailHeightPixels), _detail, _detailStyle);
            }
        }
    }
}

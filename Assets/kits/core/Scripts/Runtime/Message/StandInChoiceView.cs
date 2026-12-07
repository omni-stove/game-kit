using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Runtime
{
    // 差し替えの Prefab が空のときだけ使う仮の選択肢。uGUI にしないのは、Canvas も EventSystem も無い空のシーンに置くだけで読めるようにするため。
    // 指している選択肢を文字でなく四角の印で示すのは、仮の部品にも表示の文言を持たせないため。
    [DisallowMultipleComponent]
    public sealed class StandInChoiceView : ChoiceView
    {
        public const float WidthFraction = 0.6f;
        public const float RowHeightPixels = 40f;
        public const float GapPixels = 8f;
        public const float MarkSizePixels = 10f;

        // 台詞の窓 (画面の下 28%) に重ならないよう、選択肢は画面の上の方に並べる。
        public const float TopFraction = 0.15f;

        private string[] _options = Array.Empty<string>();
        private int _selected;
        private bool _visible;
        private GUIStyle _style;

        public bool IsVisible => _visible;

        public IReadOnlyList<string> Options => _options;

        public int Selected => _selected;

        public override void Show(IReadOnlyList<string> options, int selected)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            _options = new string[options.Count];
            for (var i = 0; i < _options.Length; i++)
            {
                _options[i] = options[i] ?? string.Empty;
            }

            _selected = selected;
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
            _style ??= new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, wordWrap = true };

            var width = Screen.width * WidthFraction;
            var x = (Screen.width - width) / 2f;
            var y = Screen.height * TopFraction;
            for (var i = 0; i < _options.Length; i++)
            {
                var row = new Rect(x, y + (i * (RowHeightPixels + GapPixels)), width, RowHeightPixels);
                GUI.Box(row, _options[i], _style);
                if (i == _selected)
                {
                    var mark = new Rect(row.x - MarkSizePixels - GapPixels, row.center.y - (MarkSizePixels / 2f), MarkSizePixels, MarkSizePixels);
                    GUI.DrawTexture(mark, Texture2D.whiteTexture);
                }
            }
        }
    }
}

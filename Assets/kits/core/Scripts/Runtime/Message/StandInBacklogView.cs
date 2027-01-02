using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Runtime
{
    // 差し替えの Prefab が空のときだけ使う仮のバックログ。uGUI にしないのは、Canvas も EventSystem も無い空のシーンに置くだけで読めるようにするため。
    // 指している台詞を一番下に置き、そこから古い台詞を上へ並べる。
    [DisallowMultipleComponent]
    public sealed class StandInBacklogView : BacklogView
    {
        public const float MarginPixels = 24f;
        public const float SpeakerHeightPixels = 28f;
        public const float BodyHeightPixels = 44f;
        public const float GapPixels = 10f;
        public const int DrawDepth = -10;

        private BacklogLine[] _lines = Array.Empty<BacklogLine>();
        private int _selected;
        private bool _visible;
        private StandInRubyDrawer _speakerDrawer;
        private StandInRubyDrawer _bodyDrawer;

        public bool IsVisible => _visible;

        public IReadOnlyList<BacklogLine> Lines => _lines;

        public int Selected => _selected;

        public override void Show(IReadOnlyList<BacklogLine> lines, int selected)
        {
            if (lines == null)
            {
                throw new ArgumentNullException(nameof(lines));
            }

            _lines = new BacklogLine[lines.Count];
            for (var i = 0; i < _lines.Length; i++)
            {
                _lines[i] = lines[i];
            }

            _selected = selected;
            _visible = true;
        }

        public override void Hide()
        {
            _visible = false;
        }

        // bounds は OnGUI の座標でのセーフエリア。
        public static Rect WindowRect(Rect bounds)
        {
            return new Rect(bounds.x + MarginPixels, bounds.y + MarginPixels, bounds.width - (MarginPixels * 2f), bounds.height - (MarginPixels * 2f));
        }

        private void OnGUI()
        {
            if (!_visible)
            {
                return;
            }

            // GUI.skin は OnGUI の中でしか読めないので、最初に描くときに作る。
            _speakerDrawer ??= new StandInRubyDrawer(new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold });
            _bodyDrawer ??= new StandInRubyDrawer(new GUIStyle(GUI.skin.label) { wordWrap = true, alignment = TextAnchor.UpperLeft });

            // 台詞の窓より手前に描く。重ねて 2 度描くのは、既定の箱が半ば透けていて、後ろの台詞の窓の文と混ざって読めなくなるため。
            GUI.depth = DrawDepth;
            var window = WindowRect(SafeAreaScreen.GuiRect());
            GUI.Box(window, GUIContent.none);
            GUI.Box(window, GUIContent.none);

            var inner = new Rect(window.x + MarginPixels, window.y + MarginPixels, window.width - (MarginPixels * 2f), window.height - (MarginPixels * 2f));
            var rowHeight = SpeakerHeightPixels + BodyHeightPixels + GapPixels;
            var bottom = inner.yMax;
            for (var i = Math.Max(0, _selected); i < _lines.Length; i++)
            {
                var top = bottom - rowHeight;
                if (top < inner.y)
                {
                    break;
                }

                var line = _lines[i];
                var bodyTop = top;
                if (line.Speaker.Length > 0)
                {
                    _speakerDrawer.Draw(new Rect(inner.x, top, inner.width, SpeakerHeightPixels), line.RubySpeaker);
                }

                bodyTop += SpeakerHeightPixels;
                _bodyDrawer.Draw(new Rect(inner.x, bodyTop, inner.width, BodyHeightPixels), line.RubyBody);
                bottom = top;
            }
        }
    }
}

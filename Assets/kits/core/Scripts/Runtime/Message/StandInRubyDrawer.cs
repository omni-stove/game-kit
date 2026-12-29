using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 仮の部品が OnGUI でルビ付きの文を描く手順。IMGUI にはルビも行間の指定も無いので、ルビのある文だけ行に分けて 1 行ずつ描く。
    public sealed class StandInRubyDrawer
    {
        public const float RubyScale = 0.5f;
        public const int MinRubyFontSize = 8;

        private readonly GUIStyle _style;
        private readonly GUIStyle _lineStyle;
        private readonly GUIStyle _rubyStyle;
        private const int MaxCached = 256;

        private readonly Dictionary<RubyText, Cached> _cache = new Dictionary<RubyText, Cached>();

        private readonly struct Cached
        {
            public readonly float Width;
            public readonly IReadOnlyList<RubyText> Lines;

            public Cached(float width, IReadOnlyList<RubyText> lines)
            {
                Width = width;
                Lines = lines;
            }
        }

        // OnGUI の中で作る。揃え方は style の MiddleCenter だけを中央とし、ほかは左上とする。
        public StandInRubyDrawer(GUIStyle style)
        {
            _style = style ?? throw new ArgumentNullException(nameof(style));
            _lineStyle = new GUIStyle(style)
            {
                padding = new RectOffset(),
                wordWrap = false,
                alignment = TextAnchor.UpperLeft,
                clipping = TextClipping.Overflow,
            };
            _lineStyle.normal.background = null;
            _lineStyle.normal.scaledBackgrounds = Array.Empty<Texture2D>();
            _rubyStyle = new GUIStyle(_lineStyle) { fontSize = Mathf.Max(MinRubyFontSize, Mathf.RoundToInt(style.lineHeight * RubyScale)) };
        }

        public void Draw(Rect rect, RubyText text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (!text.HasRuby)
            {
                GUI.Label(rect, text.Body, _style);
                return;
            }

            GUI.Label(rect, GUIContent.none, _style);
            var inner = _style.padding.Remove(rect);
            if (!_cache.TryGetValue(text, out var cached) || !Mathf.Approximately(inner.width, cached.Width))
            {
                // 描き手 1 つで複数の文を描く画面があるので、文ごとに結果を持つ。無限に増えないよう上限で捨てる。
                if (_cache.Count >= MaxCached)
                {
                    _cache.Clear();
                }

                cached = new Cached(inner.width, text.Wrap(inner.width, s => WidthOf(_lineStyle, s)));
                _cache[text] = cached;
            }

            var lines = cached.Lines;
            var centered = _style.alignment == TextAnchor.MiddleCenter;
            var rubyHeight = _rubyStyle.lineHeight;
            var rowHeight = rubyHeight + _lineStyle.lineHeight;
            var y = centered ? inner.center.y - (lines.Count * rowHeight / 2f) : inner.y;
            foreach (var line in lines)
            {
                var width = WidthOf(_lineStyle, line.Body);
                var x = centered ? inner.center.x - (width / 2f) : inner.x;
                GUI.Label(new Rect(x, y + rubyHeight, width, _lineStyle.lineHeight), line.Body, _lineStyle);
                foreach (var span in line.Spans)
                {
                    var left = WidthOf(_lineStyle, line.Body.Substring(0, span.Start));
                    var right = WidthOf(_lineStyle, line.Body.Substring(0, span.End));
                    var rubyWidth = WidthOf(_rubyStyle, span.Reading);

                    // 親文字より長いルビが行の頭で窓の外へ出ないよう、左端で止める。
                    var rubyX = Mathf.Max(inner.x, x + ((left + right - rubyWidth) / 2f));
                    GUI.Label(new Rect(rubyX, y, rubyWidth, rubyHeight), span.Reading, _rubyStyle);
                }

                y += rowHeight;
            }
        }

        private static float WidthOf(GUIStyle style, string text)
        {
            return text.Length == 0 ? 0f : style.CalcSize(new GUIContent(text)).x;
        }
    }
}

using System.Globalization;
using UnityEngine;

namespace Rpg.Runtime
{
    // 差し替えの Prefab が空のときだけ使う仮のメニューの画面。uGUI にしないのは、Canvas も EventSystem も無い空のシーンに置くだけで読めるようにするため。
    // 指している項目は四角の印で、ステータスの上がり下がりは数と色で示し、仮の部品に文言を持たせない。
    [DisallowMultipleComponent]
    public sealed class StandInMenuView : MenuView
    {
        public const float MarginPixels = 16f;
        public const float GapPixels = 6f;
        public const float ListWidthFraction = 0.4f;
        public const float PanelWidthFraction = 0.45f;
        public const float TitleHeightPixels = 26f;
        public const float RowHeightPixels = 30f;
        public const float LineHeightPixels = 22f;
        public const float MessageHeightPixels = 36f;
        public const float DetailHeightPixels = 56f;
        public const float MarkSizePixels = 10f;
        public const float DisabledAlpha = 0.4f;

        public static readonly Color UpColor = new Color(0.45f, 0.95f, 0.5f);
        public static readonly Color DownColor = new Color(1f, 0.45f, 0.4f);

        private MenuScreenState _state;
        private bool _visible;
        private GUIStyle _titleStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _valueStyle;
        private GUIStyle _boxStyle;

        public bool IsVisible => _visible;

        public MenuScreenState Current => _state;

        public override void Show(MenuScreenState state)
        {
            _state = state ?? throw new System.ArgumentNullException(nameof(state));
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
            _titleStyle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            _labelStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft };
            _valueStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight };
            _boxStyle ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, wordWrap = true };

            var top = MarginPixels;
            if (_state.Message.Length > 0)
            {
                GUI.Box(new Rect(MarginPixels, top, Screen.width - (2f * MarginPixels), MessageHeightPixels), _state.Message, _boxStyle);
                top += MessageHeightPixels + GapPixels;
            }

            DrawList(top);
            DrawPanel(top);
            if (_state.Detail.Length > 0)
            {
                GUI.Box(
                    new Rect(MarginPixels, Screen.height - MarginPixels - DetailHeightPixels, Screen.width - (2f * MarginPixels), DetailHeightPixels),
                    _state.Detail,
                    _boxStyle);
            }
        }

        private void DrawList(float top)
        {
            var x = MarginPixels + MarkSizePixels + GapPixels;
            var width = Screen.width * ListWidthFraction;
            var y = top;
            if (_state.Title.Length > 0)
            {
                GUI.Label(new Rect(x, y, width, TitleHeightPixels), _state.Title, _titleStyle);
                y += TitleHeightPixels;
            }

            for (var i = 0; i < _state.Rows.Count; i++)
            {
                var entry = _state.Rows[i];
                var row = new Rect(x, y, width, RowHeightPixels);
                var color = GUI.color;
                if (!entry.Enabled)
                {
                    GUI.color = new Color(color.r, color.g, color.b, DisabledAlpha);
                }

                GUI.Box(row, GUIContent.none);
                var inner = new Rect(row.x + GapPixels, row.y, row.width - (2f * GapPixels), row.height);
                GUI.Label(inner, entry.Label, _labelStyle);
                if (entry.Value.Length > 0)
                {
                    GUI.Label(inner, entry.Value, _valueStyle);
                }

                GUI.color = color;
                if (i == _state.Selected)
                {
                    GUI.DrawTexture(
                        new Rect(row.x - MarkSizePixels - GapPixels, row.center.y - (MarkSizePixels / 2f), MarkSizePixels, MarkSizePixels), Texture2D.whiteTexture);
                }

                y += RowHeightPixels + GapPixels;
            }
        }

        private void DrawPanel(float top)
        {
            if (_state.Facts.Count == 0 && _state.Stats.Count == 0)
            {
                return;
            }

            var width = Screen.width * PanelWidthFraction;
            var x = Screen.width - MarginPixels - width;
            var lines = _state.Facts.Count + _state.Stats.Count;
            GUI.Box(new Rect(x, top, width, (lines * LineHeightPixels) + (2f * GapPixels)), GUIContent.none);
            var y = top + GapPixels;
            var inner = width - (2f * GapPixels);
            foreach (var fact in _state.Facts)
            {
                var line = new Rect(x + GapPixels, y, inner, LineHeightPixels);
                GUI.Label(line, fact.Label, _labelStyle);
                GUI.Label(line, fact.Value, _valueStyle);
                y += LineHeightPixels;
            }

            foreach (var stat in _state.Stats)
            {
                var line = new Rect(x + GapPixels, y, inner, LineHeightPixels);
                GUI.Label(line, stat.Name, _labelStyle);
                var color = GUI.color;
                if (stat.Changes)
                {
                    GUI.color = stat.Difference > 0f ? UpColor : DownColor;
                    GUI.Label(line, Number(stat.Before) + " > " + Number(stat.After), _valueStyle);
                }
                else
                {
                    GUI.Label(line, Number(stat.Before), _valueStyle);
                }

                GUI.color = color;
                y += LineHeightPixels;
            }
        }

        private static string Number(float value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}

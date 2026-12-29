using GameKit.Runtime;
using UnityEngine;

namespace Adv.Runtime
{
    // 差し替えの Prefab が空のときだけ使う仮の対決の画面。uGUI にしないのは、Canvas も EventSystem も無い空のシーンに置くだけで読めるようにするため。
    // ゲージと証言の何番目かは文字でなく四角の数で示し、仮の部品に文言を持たせない。
    [DisallowMultipleComponent]
    public sealed class StandInConfrontationView : ConfrontationView
    {
        public const float MarginPixels = 16f;
        public const float GaugeCellPixels = 18f;
        public const float GapPixels = 6f;
        public const float WidthFraction = 0.7f;
        public const float RowHeightPixels = 36f;
        public const float SpeakerHeightPixels = 28f;
        public const float StatementHeightPixels = 60f;
        public const float DotPixels = 8f;
        public const float MarkSizePixels = 10f;

        // 台詞の窓 (画面の下 28%) に重ならないよう、証言と空欄は画面の上の方に並べる。
        public const float TopFraction = 0.2f;

        private ConfrontationScreen _screen;
        private bool _visible;
        private GUIStyle _boxStyle;
        private StandInRubyDrawer _statementDrawer;
        private StandInRubyDrawer _speakerDrawer;
        private GUIStyle _speakerStyle;

        public bool IsVisible => _visible;

        public ConfrontationScreen Current => _screen;

        public override void Show(ConfrontationScreen screen)
        {
            _screen = screen ?? throw new System.ArgumentNullException(nameof(screen));
            _visible = true;
        }

        public override void Hide()
        {
            _visible = false;
        }

        private void OnGUI()
        {
            if (!_visible || _screen == null)
            {
                return;
            }

            // GUI.skin は OnGUI の中でしか読めないので、最初に描くときに作る。
            _boxStyle ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _statementDrawer ??= new StandInRubyDrawer(_boxStyle);
            _speakerStyle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            _speakerDrawer ??= new StandInRubyDrawer(_speakerStyle);

            DrawGauge();
            var width = Screen.width * WidthFraction;
            var x = (Screen.width - width) / 2f;
            var y = Screen.height * TopFraction;
            if (_screen.IsOver)
            {
                GUI.Box(new Rect(x, y, width, StatementHeightPixels), _screen.GameOver, _boxStyle);
                return;
            }

            if (_screen.Busy)
            {
                return;
            }

            if (_screen.IsDeduction)
            {
                DrawBlanks(x, y, width);
            }
            else
            {
                DrawStatement(x, y, width);
            }
        }

        private void DrawGauge()
        {
            for (var i = 0; i < _screen.GaugeMax; i++)
            {
                var cell = new Rect(
                    Screen.width - MarginPixels - ((_screen.GaugeMax - i) * (GaugeCellPixels + GapPixels)), MarginPixels, GaugeCellPixels, GaugeCellPixels);
                if (i < _screen.Gauge)
                {
                    GUI.DrawTexture(cell, Texture2D.whiteTexture);
                }
                else
                {
                    GUI.Box(cell, GUIContent.none);
                }
            }
        }

        private void DrawStatement(float x, float y, float width)
        {
            if (_screen.Speaker.Length > 0)
            {
                _speakerDrawer.Draw(new Rect(x, y, width, SpeakerHeightPixels), _screen.RubySpeaker);
            }

            var box = new Rect(x, y + SpeakerHeightPixels, width, StatementHeightPixels);
            _statementDrawer.Draw(box, _screen.RubyStatement);

            // 今の文が何番目かを、文の数だけ並べた点のうち大きな 1 つで示す。
            var dotsWidth = (_screen.StatementCount * (DotPixels + GapPixels)) - GapPixels;
            var dotX = box.center.x - (dotsWidth / 2f);
            for (var i = 0; i < _screen.StatementCount; i++)
            {
                var size = i == _screen.StatementIndex ? DotPixels : DotPixels / 2f;
                var centerX = dotX + (i * (DotPixels + GapPixels)) + (DotPixels / 2f);
                GUI.DrawTexture(new Rect(centerX - (size / 2f), box.yMax + GapPixels + ((DotPixels - size) / 2f), size, size), Texture2D.whiteTexture);
            }
        }

        private void DrawBlanks(float x, float y, float width)
        {
            var rows = _screen.Blanks.Count + 1;
            for (var i = 0; i < rows; i++)
            {
                var row = new Rect(x, y + (i * (RowHeightPixels + GapPixels)), width, RowHeightPixels);
                if (i < _screen.Blanks.Count)
                {
                    var blank = _screen.Blanks[i];
                    var half = blank.Prompt.Length > 0 ? width / 2f : 0f;
                    if (half > 0f)
                    {
                        GUI.Label(new Rect(row.x, row.y, half, row.height), blank.Prompt, _speakerStyle);
                    }

                    GUI.Box(new Rect(row.x + half, row.y, row.width - half, row.height), blank.Answer, _boxStyle);
                }
                else
                {
                    GUI.Box(row, _screen.Submit, _boxStyle);
                }

                if (i == _screen.SelectedRow)
                {
                    GUI.DrawTexture(
                        new Rect(row.x - MarkSizePixels - GapPixels, row.center.y - (MarkSizePixels / 2f), MarkSizePixels, MarkSizePixels), Texture2D.whiteTexture);
                }
            }
        }
    }
}

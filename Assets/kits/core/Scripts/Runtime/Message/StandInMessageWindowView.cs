using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 差し替えの Prefab が空のときだけ使う仮の窓。uGUI にしないのは、Canvas も EventSystem も無い空のシーンに置くだけで読めるようにするため。
    // 送り待ちの印を文字にせず四角で描くのは、仮の窓にも表示の文言を持たせないため。
    [DisallowMultipleComponent]
    public sealed class StandInMessageWindowView : MessageWindowView
    {
        public const float HeightFraction = 0.28f;
        public const float MarginPixels = 16f;
        public const float SpeakerHeightPixels = 28f;
        public const float MarkSizePixels = 12f;
        public const float MarkBlinkSeconds = 0.5f;
        public const int BaseFontSize = 14;

        private RubyText _speaker = RubyText.Empty;
        private RubyText _body = RubyText.Empty;
        private bool _waiting;
        private bool _visible;
        private float _textScale = 1f;
        private StandInRubyDrawer _speakerDrawer;
        private StandInRubyDrawer _bodyDrawer;

        public bool IsVisible => _visible;

        // 文字の大きさ (AccessibilitySettings.TextScale)。1 が元の大きさ。
        public float TextScale => _textScale;

        public string Speaker => _speaker.Body;

        public RubyText RubySpeaker => _speaker;

        public string Body => _body.Body;

        public RubyText RubyBody => _body;

        public bool IsWaitingForAdvance => _waiting;

        public override void Show(string speaker, string body, bool waitingForAdvance)
        {
            ShowRuby(RubyText.Plain(speaker), RubyText.Plain(body), waitingForAdvance);
        }

        public override void ShowRuby(RubyText speaker, RubyText body, bool waitingForAdvance)
        {
            _speaker = speaker ?? RubyText.Empty;
            _body = body ?? RubyText.Empty;
            _waiting = waitingForAdvance;
            _visible = true;
        }

        public override void Hide()
        {
            _visible = false;
        }

        // 元より小さくすると読めなくなるので、1 より小さい倍率は 1 にする。SettingsMenuViewState と同じ扱い。
        public override void Use(AccessibilitySettings accessibility)
        {
            var scale = accessibility != null && accessibility.TextScale >= 1f ? accessibility.TextScale : 1f;
            if (Mathf.Approximately(scale, _textScale))
            {
                return;
            }

            _textScale = scale;

            // ルビの大きさは描き手を作るときの行の高さで決まるので、作り直す。
            _speakerDrawer = null;
            _bodyDrawer = null;
        }

        // bounds は OnGUI の座標でのセーフエリア。窓はその下の縁に沿わせる。
        public static Rect WindowRect(Rect bounds)
        {
            var height = bounds.height * HeightFraction;
            return new Rect(bounds.x + MarginPixels, bounds.yMax - height - MarginPixels, bounds.width - (MarginPixels * 2f), height);
        }

        private void OnGUI()
        {
            if (!_visible)
            {
                return;
            }

            // GUI.skin は OnGUI の中でしか読めないので、最初に描くときに作る。
            _speakerDrawer ??= new StandInRubyDrawer(Scaled(new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold }));
            _bodyDrawer ??= new StandInRubyDrawer(Scaled(new GUIStyle(GUI.skin.label) { wordWrap = true, alignment = TextAnchor.UpperLeft }));

            var window = WindowRect(SafeAreaScreen.GuiRect());
            GUI.Box(window, GUIContent.none);

            var inner = new Rect(window.x + MarginPixels, window.y + MarginPixels, window.width - (MarginPixels * 2f), window.height - (MarginPixels * 2f));
            var bodyTop = inner.y;
            if (_speaker.Body.Length > 0)
            {
                var speakerHeight = SpeakerHeightPixels * _textScale;
                _speakerDrawer.Draw(new Rect(inner.x, inner.y, inner.width, speakerHeight), _speaker);
                bodyTop += speakerHeight;
            }

            _bodyDrawer.Draw(new Rect(inner.x, bodyTop, inner.width, inner.yMax - bodyTop), _body);

            if (_waiting && Mathf.Repeat(Time.unscaledTime, MarkBlinkSeconds * 2f) < MarkBlinkSeconds)
            {
                var mark = new Rect(inner.xMax - MarkSizePixels, inner.yMax - MarkSizePixels, MarkSizePixels, MarkSizePixels);
                GUI.DrawTexture(mark, Texture2D.whiteTexture);
            }
        }

        // 元の大きさのときは文字の大きさを決めず、スキンの大きさのまま描く。設定を入れる前と見た目を変えないため。
        private GUIStyle Scaled(GUIStyle style)
        {
            if (_textScale > 1f)
            {
                style.fontSize = Mathf.RoundToInt(BaseFontSize * _textScale);
            }

            return style;
        }
    }
}

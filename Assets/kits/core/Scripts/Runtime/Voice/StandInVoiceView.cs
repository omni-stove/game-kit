using UnityEngine;

namespace GameKit.Runtime
{
    // 差し替えの Prefab が空のときだけ使う仮の声の欄。uGUI にしないのは、Canvas も EventSystem も無い空のシーンに置くだけで読めるようにするため。
    // 話している間の印を文字にせず四角で描くのは、仮の欄にも表示の文言を持たせないため。
    [DisallowMultipleComponent]
    public sealed class StandInVoiceView : VoiceView
    {
        public const float DefaultWidthFraction = 0.5f;
        public const float DefaultMarginPixels = 12f;
        public const float DefaultLineHeightPixels = 24f;
        public const float DefaultMarkSizePixels = 14f;
        public const float DefaultMarkBlinkSeconds = 0.25f;
        public const float DefaultResultSeconds = 4f;
        public const float DefaultReplySeconds = 4f;

        [SerializeField, Range(0f, 1f), Tooltip("欄の幅の、画面の幅に対する割合")]
        private float _widthFraction = DefaultWidthFraction;

        [SerializeField, Min(0f), Tooltip("画面の上と下の縁から欄を離すピクセル")]
        private float _marginPixels = DefaultMarginPixels;

        [SerializeField, Min(0f), Tooltip("1 行の高さのピクセル")]
        private float _lineHeightPixels = DefaultLineHeightPixels;

        [SerializeField, Min(0f), Tooltip("話している間の印の一辺のピクセル")]
        private float _markSizePixels = DefaultMarkSizePixels;

        [SerializeField, Min(0f), Tooltip("聞いている間の印の、点く・消えるそれぞれの秒。0 なら点けたままにする")]
        private float _markBlinkSeconds = DefaultMarkBlinkSeconds;

        [SerializeField, Min(0f), Tooltip("認識した文と決まった命令を出しておく秒")]
        private float _resultSeconds = DefaultResultSeconds;

        [SerializeField, Min(0f), Tooltip("返事の字幕を出しておく秒")]
        private float _replySeconds = DefaultReplySeconds;

        [SerializeField, Tooltip("聞いている間の印の色")]
        private Color _listeningColor = new Color(1f, 0.3f, 0.25f);

        [SerializeField, Tooltip("認識している間の印の色")]
        private Color _recognizingColor = new Color(1f, 0.85f, 0.3f);

        [SerializeField, Tooltip("断った訳の文字の色")]
        private Color _refusedColor = new Color(1f, 0.55f, 0.5f);

        private string _hint = string.Empty;
        private string _heard = string.Empty;
        private string _line = string.Empty;
        private string _speaker = string.Empty;
        private string _reply = string.Empty;
        private bool _refused;
        private float _resultUntil = float.NegativeInfinity;
        private float _replyUntil = float.NegativeInfinity;
        private GUIStyle _style;

        public string Hint => _hint;

        public VoiceListening Listening { get; private set; }

        public string Heard => _heard;

        public string Line => _line;

        public bool Refused => _refused;

        public string Speaker => _speaker;

        public string Reply => _reply;

        public float ResultSeconds
        {
            get => _resultSeconds;
            set => _resultSeconds = NonNegative(value);
        }

        public float ReplySeconds
        {
            get => _replySeconds;
            set => _replySeconds = NonNegative(value);
        }

        // 出しておく秒の内か。描かない EditMode のテストからも、いつ消えるかを確かめられるようにする。
        public bool ShowsResultAt(float unscaledTime)
        {
            return unscaledTime < _resultUntil;
        }

        public bool ShowsReplyAt(float unscaledTime)
        {
            return unscaledTime < _replyUntil && _reply.Length > 0;
        }

        // 聞いている間は点滅させ、認識している間は点けたままにする。
        public bool ShowsMarkAt(float unscaledTime)
        {
            switch (Listening)
            {
                case VoiceListening.Listening:
                    return !(_markBlinkSeconds > 0f) || Mathf.Repeat(unscaledTime, _markBlinkSeconds * 2f) < _markBlinkSeconds;
                case VoiceListening.Recognizing:
                    return true;
                default:
                    return false;
            }
        }

        public override void ShowHint(string hint)
        {
            _hint = hint ?? string.Empty;
        }

        public override void ShowListening(VoiceListening listening)
        {
            Listening = listening;
        }

        public override void ShowResult(string heard, string line, bool refused)
        {
            _heard = heard ?? string.Empty;
            _line = line ?? string.Empty;
            _refused = refused;
            _resultUntil = Time.unscaledTime + _resultSeconds;
        }

        public override void ShowReply(string speaker, string line)
        {
            _speaker = speaker ?? string.Empty;
            _reply = line ?? string.Empty;
            _replyUntil = Time.unscaledTime + _replySeconds;
        }

        private static float NonNegative(float value)
        {
            return value >= 0f && !float.IsInfinity(value) ? value : 0f;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            // GUI.skin は OnGUI の中でしか読めないので、最初に描くときに作る。
            _style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false };

            var bounds = SafeAreaScreen.GuiRect();
            var width = bounds.width * _widthFraction;
            var x = bounds.x + ((bounds.width - width) * 0.5f);
            var y = bounds.y + _marginPixels;
            var now = Time.unscaledTime;

            if (_hint.Length > 0 || Listening != VoiceListening.Idle)
            {
                if (ShowsMarkAt(now))
                {
                    var color = GUI.color;
                    GUI.color = Listening == VoiceListening.Listening ? _listeningColor : _recognizingColor;
                    GUI.DrawTexture(
                        new Rect(x - _markSizePixels - _marginPixels, y + ((_lineHeightPixels - _markSizePixels) * 0.5f), _markSizePixels, _markSizePixels),
                        Texture2D.whiteTexture);
                    GUI.color = color;
                }

                GUI.Label(new Rect(x, y, width, _lineHeightPixels), _hint, _style);
                y += _lineHeightPixels;
            }

            if (ShowsResultAt(now))
            {
                if (_heard.Length > 0)
                {
                    GUI.Label(new Rect(x, y, width, _lineHeightPixels), _heard, _style);
                    y += _lineHeightPixels;
                }

                var color = GUI.contentColor;
                if (_refused)
                {
                    GUI.contentColor = _refusedColor;
                }

                GUI.Label(new Rect(x, y, width, _lineHeightPixels), _line, _style);
                GUI.contentColor = color;
            }

            if (ShowsReplyAt(now))
            {
                var bottom = bounds.yMax - _marginPixels - _lineHeightPixels;
                var text = _speaker.Length > 0 ? _speaker + "  " + _reply : _reply;
                GUI.Box(new Rect(x, bottom, width, _lineHeightPixels), GUIContent.none);
                GUI.Label(new Rect(x, bottom, width, _lineHeightPixels), text, _style);
            }
        }
    }
}

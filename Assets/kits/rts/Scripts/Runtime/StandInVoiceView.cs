using GameKit.Runtime;
using UnityEngine;

namespace Rts.Runtime
{
    // 差し替えの Prefab が空のときだけ使う仮の声の欄。uGUI にしないのは、Canvas も EventSystem も無い空のシーンに置くだけで読めるようにするため。
    // 話している間の印を文字にせず四角で描くのは、仮の欄にも表示の文言を持たせないため。
    [DisallowMultipleComponent]
    public sealed class StandInVoiceView : VoiceView
    {
        public const float WidthFraction = 0.5f;
        public const float MarginPixels = 12f;
        public const float LineHeightPixels = 24f;
        public const float MarkSizePixels = 14f;
        public const float MarkBlinkSeconds = 0.25f;
        public const float ResultSeconds = 4f;
        public const float ReplySeconds = 4f;

        private static readonly Color _listeningColor = new Color(1f, 0.3f, 0.25f);
        private static readonly Color _recognizingColor = new Color(1f, 0.85f, 0.3f);
        private static readonly Color _refusedColor = new Color(1f, 0.55f, 0.5f);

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
            _resultUntil = Time.unscaledTime + ResultSeconds;
        }

        public override void ShowReply(string speaker, string line)
        {
            _speaker = speaker ?? string.Empty;
            _reply = line ?? string.Empty;
            _replyUntil = Time.unscaledTime + ReplySeconds;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            // GUI.skin は OnGUI の中でしか読めないので、最初に描くときに作る。
            _style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false };

            var width = Screen.width * WidthFraction;
            var x = (Screen.width - width) * 0.5f;
            var y = MarginPixels;
            var now = Time.unscaledTime;

            if (_hint.Length > 0 || Listening != VoiceListening.Idle)
            {
                if (Listening != VoiceListening.Idle && (Listening == VoiceListening.Recognizing || Mathf.Repeat(now, MarkBlinkSeconds * 2f) < MarkBlinkSeconds))
                {
                    var color = GUI.color;
                    GUI.color = Listening == VoiceListening.Listening ? _listeningColor : _recognizingColor;
                    GUI.DrawTexture(new Rect(x - MarkSizePixels - MarginPixels, y + ((LineHeightPixels - MarkSizePixels) * 0.5f), MarkSizePixels, MarkSizePixels), Texture2D.whiteTexture);
                    GUI.color = color;
                }

                GUI.Label(new Rect(x, y, width, LineHeightPixels), _hint, _style);
                y += LineHeightPixels;
            }

            if (now < _resultUntil)
            {
                if (_heard.Length > 0)
                {
                    GUI.Label(new Rect(x, y, width, LineHeightPixels), _heard, _style);
                    y += LineHeightPixels;
                }

                var color = GUI.contentColor;
                if (_refused)
                {
                    GUI.contentColor = _refusedColor;
                }

                GUI.Label(new Rect(x, y, width, LineHeightPixels), _line, _style);
                GUI.contentColor = color;
            }

            if (now < _replyUntil && _reply.Length > 0)
            {
                var bottom = Screen.height - MarginPixels - LineHeightPixels;
                var text = _speaker.Length > 0 ? _speaker + "  " + _reply : _reply;
                GUI.Box(new Rect(x, bottom, width, LineHeightPixels), GUIContent.none);
                GUI.Label(new Rect(x, bottom, width, LineHeightPixels), text, _style);
            }
        }
    }
}

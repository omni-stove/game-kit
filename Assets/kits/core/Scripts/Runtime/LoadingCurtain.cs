using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // ゲームがロード画面を渡さないときの仮の幕と進み具合の棒、その上のヒントの文。
    // IMGUI で描くのは、キットの流れが UI のパッケージに依存しないようにするため。
    // 文は持たない。呼ぶ側が渡した文 (Hint) か、渡したキー (HintKey) を Use で受けた表で引いた文を出す。
    [DisallowMultipleComponent]
    public sealed class LoadingCurtain : MonoBehaviour, ILoadingScreen
    {
        public const string ObjectName = "LoadingCurtain";

        public const float BarHeight = 6f;

        public const float BarMargin = 24f;

        // ヒントの文は画面の縦の真ん中から、この割合の高さの中に書く。
        public const float HintTop = 0.5f;

        public const float HintHeight = 0.3f;

        // HUD やメニュー (深さ 0) より手前に描くよう、小さい深さにする。
        public const int GuiDepth = -1000;

        public static readonly Color CurtainColor = Color.black;

        public static readonly Color BarColor = new Color(1f, 1f, 1f, 0.8f);

        public static readonly Color HintColor = Color.white;

        private string _hint;
        private string _hintKey;
        private TextLookup _text;
        private GUIStyle _hintStyle;

        public float Darkness { get; private set; }

        public float Progress { get; private set; }

        // 言語を切り替えても同じヒントを新しい言語で出したいときは、文でなくキーを渡す。文とキーは後から渡した方を使う。
        public string Hint
        {
            get => _hint;
            set
            {
                _hint = value;
                _hintKey = null;
            }
        }

        public string HintKey
        {
            get => _hintKey;
            set
            {
                _hintKey = value;
                _hint = null;
            }
        }

        // 今出すヒントの文。無ければ null。
        public string HintText => HintTextOf(_hint, _hintKey, _text);

        // 表が無ければ、どのキーを引いたかが画面で分かるようキーをそのまま出す。TextLookup の引き先が無いときと同じにするため。
        public static string HintTextOf(string hint, string hintKey, TextLookup text)
        {
            if (!string.IsNullOrEmpty(hint))
            {
                return hint;
            }

            if (string.IsNullOrEmpty(hintKey))
            {
                return null;
            }

            return text != null ? text.Get(hintKey) : hintKey;
        }

        // 進み具合の棒は暗転しきってから出す。暗くなる途中で棒だけが先に見えないようにするため。
        public static bool ShowsBar(float darkness, float progress)
        {
            return darkness >= 1f && progress > 0f;
        }

        public static Rect CurtainRect(float screenWidth, float screenHeight)
        {
            return new Rect(0f, 0f, screenWidth, screenHeight);
        }

        public static Rect BarRect(float screenWidth, float screenHeight, float progress)
        {
            var width = Mathf.Max(0f, screenWidth - (BarMargin * 2f)) * Mathf.Clamp01(progress);
            return new Rect(BarMargin, screenHeight - BarMargin - BarHeight, width, BarHeight);
        }

        public static Rect HintRect(float screenWidth, float screenHeight)
        {
            return HintRect(ScreenSafeArea.Full(screenWidth, screenHeight));
        }

        // 暗転は画面いっぱいのまま、文だけをセーフエリアの内に書く。
        public static Rect HintRect(ScreenSafeArea area)
        {
            var width = area.InnerWidth;
            var height = area.InnerHeight;
            return new Rect(area.Left + BarMargin, area.Top + (height * HintTop), Mathf.Max(0f, width - (BarMargin * 2f)), height * HintHeight);
        }

        public void Use(TextLookup text)
        {
            _text = text;
        }

        public void Show(float darkness, float progress)
        {
            Darkness = Mathf.Clamp01(darkness);
            Progress = Mathf.Clamp01(progress);
        }

        public void ClearHint()
        {
            _hint = null;
            _hintKey = null;
        }

        private void OnGUI()
        {
            if (Darkness <= 0f)
            {
                return;
            }

            var width = Screen.width;
            var height = Screen.height;
            GUI.depth = GuiDepth;
            var color = GUI.color;
            GUI.color = new Color(CurtainColor.r, CurtainColor.g, CurtainColor.b, CurtainColor.a * Darkness);
            GUI.DrawTexture(CurtainRect(width, height), Texture2D.whiteTexture);
            if (ShowsBar(Darkness, Progress))
            {
                GUI.color = BarColor;
                GUI.DrawTexture(BarRect(width, height, Progress), Texture2D.whiteTexture);
            }

            var hint = HintText;
            if (!string.IsNullOrEmpty(hint))
            {
                // GUI.skin は OnGUI の中でしか読めないので、ここで 1 度だけ作る。
                _hintStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
                GUI.color = new Color(HintColor.r, HintColor.g, HintColor.b, HintColor.a * Darkness);
                GUI.Label(HintRect(SafeAreaScreen.Current), hint, _hintStyle);
            }

            GUI.color = color;
        }
    }
}

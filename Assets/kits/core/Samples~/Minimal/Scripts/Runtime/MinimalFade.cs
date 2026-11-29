using GameKit.Runtime;
using UnityEngine;

namespace GameKit.Samples.Minimal
{
    // ロード画面の欄が空のときの仮の暗転。IMGUI で描くのは、MinimalHud と同じく core が UI のパッケージに依存しないため。
    public sealed class MinimalFade : MonoBehaviour, ILoadingScreen
    {
        public const float BarHeight = 6f;

        public const float BarMargin = 24f;

        // HUD (深さ 0) より手前に描くよう、小さい深さにする。
        public const int GuiDepth = -100;

        public static readonly Color CurtainColor = Color.black;

        public static readonly Color BarColor = new Color(1f, 1f, 1f, 0.8f);

        public float Darkness { get; private set; }

        public float Progress { get; private set; }

        // 暗転の上に出すヒントの文。null なら出さない。文は呼ぶ側が今の言語で引いて渡す。
        public string Hint { get; set; }

        public void Show(float darkness, float progress)
        {
            Darkness = Mathf.Clamp01(darkness);
            Progress = Mathf.Clamp01(progress);
        }

        private void OnGUI()
        {
            if (Darkness <= 0f)
            {
                return;
            }

            GUI.depth = GuiDepth;
            var color = GUI.color;
            GUI.color = new Color(CurtainColor.r, CurtainColor.g, CurtainColor.b, CurtainColor.a * Darkness);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            if (Darkness >= 1f && Progress > 0f)
            {
                var width = (Screen.width - (BarMargin * 2f)) * Progress;
                GUI.color = BarColor;
                GUI.DrawTexture(new Rect(BarMargin, Screen.height - BarMargin - BarHeight, width, BarHeight), Texture2D.whiteTexture);
            }

            if (!string.IsNullOrEmpty(Hint))
            {
                GUI.color = new Color(1f, 1f, 1f, Darkness);
                var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
                GUI.Label(new Rect(BarMargin, Screen.height * 0.5f, Screen.width - (BarMargin * 2f), Screen.height * 0.3f), Hint, style);
            }

            GUI.color = color;
        }
    }
}

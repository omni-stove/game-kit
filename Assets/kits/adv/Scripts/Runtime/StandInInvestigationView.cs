using UnityEngine;

namespace Adv.Runtime
{
    // 差し替えの Prefab が空のときだけ使う仮の調査の画面。uGUI にしないのは、Canvas も EventSystem も無い空のシーンに置くだけで読めるようにするため。
    // 調べる所の割合を画面いっぱいに当てるのは、仮の背景が画面いっぱいに広がるため。指す所と調べた印は文字でなく四角で示し、仮の部品に文言を持たせない。
    [DisallowMultipleComponent]
    public sealed class StandInInvestigationView : InvestigationView
    {
        public const float MarginPixels = 16f;
        public const float LabelHeightPixels = 28f;
        public const float CursorSizePixels = 14f;
        public const float MarkSizePixels = 10f;

        private InvestigationScreen _screen;
        private bool _visible;
        private GUIStyle _labelStyle;

        public bool IsVisible => _visible;

        public InvestigationScreen Current => _screen;

        public override void Show(InvestigationScreen screen)
        {
            _screen = screen ?? throw new System.ArgumentNullException(nameof(screen));
            _visible = true;
        }

        public override void Hide()
        {
            _visible = false;
        }

        // area は背景の割合 (左上が原点)。
        public static Rect ToPixels(Rect area, float width, float height)
        {
            return new Rect(area.x * width, area.y * height, area.width * width, area.height * height);
        }

        private void OnGUI()
        {
            if (!_visible || _screen == null)
            {
                return;
            }

            // GUI.skin は OnGUI の中でしか読めないので、最初に描くときに作る。
            _labelStyle ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleLeft };

            if (_screen.PlaceName.Length > 0)
            {
                var size = _labelStyle.CalcSize(new GUIContent(_screen.PlaceName));
                GUI.Box(new Rect(MarginPixels, MarginPixels, size.x + MarginPixels, LabelHeightPixels), _screen.PlaceName, _labelStyle);
            }

            for (var i = 0; i < _screen.Spots.Count; i++)
            {
                var spot = _screen.Spots[i];
                var rect = ToPixels(spot.Area, Screen.width, Screen.height);
                if (spot.Examined)
                {
                    GUI.DrawTexture(new Rect(rect.xMax - MarkSizePixels, rect.y, MarkSizePixels, MarkSizePixels), Texture2D.whiteTexture);
                }

                if (i == _screen.Pointed && !_screen.Busy)
                {
                    GUI.Box(rect, GUIContent.none);
                    GUI.DrawTexture(new Rect(rect.center.x - (CursorSizePixels / 2f), rect.center.y - (CursorSizePixels / 2f), CursorSizePixels, CursorSizePixels), Texture2D.whiteTexture);
                }
            }
        }
    }
}

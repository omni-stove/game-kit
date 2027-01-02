using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 今の画面の大きさとセーフエリアを読む口。仮の画面 (OnGUI) とタッチ操作と SafeAreaFitter はここから読む。
    public static class SafeAreaScreen
    {
        // null なら Screen から読む。テストでノッチのある機種を再現するときや、機種の余白を足したいゲームが差し替える。
        public static Func<ScreenSafeArea> Source { get; set; }

        public static ScreenSafeArea Current => Source != null ? Source() : Of(Screen.width, Screen.height, Screen.safeArea);

        public static ScreenSafeArea Of(float screenWidth, float screenHeight, Rect safeArea)
        {
            return ScreenSafeArea.Of(screenWidth, screenHeight, safeArea.x, safeArea.y, safeArea.width, safeArea.height);
        }

        // OnGUI の座標 (左上が 0) でのセーフエリア。余白の無い画面では画面いっぱいになる。
        public static Rect GuiRect()
        {
            return GuiRect(Current);
        }

        public static Rect GuiRect(ScreenSafeArea area)
        {
            return new Rect(area.Left, area.Top, area.InnerWidth, area.InnerHeight);
        }

        // 画面の座標 (左下が 0) でのセーフエリア。
        public static Rect ScreenRect(ScreenSafeArea area)
        {
            return new Rect(area.Left, area.Bottom, area.InnerWidth, area.InnerHeight);
        }
    }
}

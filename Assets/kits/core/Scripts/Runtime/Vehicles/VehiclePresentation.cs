namespace GameKit.Runtime
{
    // 専用サーバーには画面が無く、見せる相手がいないので、乗り物の見た目の部品 (歩き方・壊れた演出) を止める。
    internal static class VehiclePresentation
    {
        public static bool IsDisabled
        {
            get
            {
#if UNITY_SERVER
                return true;
#else
                return false;
#endif
            }
        }
    }
}

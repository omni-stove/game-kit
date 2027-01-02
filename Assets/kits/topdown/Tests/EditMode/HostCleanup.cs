using System.Reflection;
using GameKit.Runtime;

namespace TopDown.Tests
{
    // Edit Mode では OnDestroy が走らず、KitHost の後片付けの入り口は core のテストにだけ開いているので、Play で GameObject を消したときと同じくリフレクションで呼ぶ。
    internal static class HostCleanup
    {
        public static void Release(KitHost host)
        {
            if (host == null)
            {
                return;
            }

            typeof(KitHost).GetMethod("Release", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(host, null);
        }
    }
}

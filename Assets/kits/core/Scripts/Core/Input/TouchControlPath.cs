using System;

namespace GameKit.Core
{
    internal static class TouchControlPath
    {
        // 空白だけを「書かない」と読まずに断るのは、書き損じたパスで黙って割り当ての方へ回らないようにするため。
        // パスの中身は Input System の無い Core では確かめられないので、部品が使うときに確かめる。
        public static string Optional(string controlPath, string paramName)
        {
            if (controlPath == null)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(controlPath))
            {
                throw new ArgumentException(paramName + " must not be blank; leave it out to use the action's gamepad binding", paramName);
            }

            return controlPath.Trim();
        }
    }
}

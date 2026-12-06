using System;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    public static class InputActionsJson
    {
        // InputActionAsset.FromJson は形の誤りをいろいろな例外で返すので、読めない入力の定義として FormatException にそろえる。
        public static InputActionAsset Parse(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            try
            {
                return InputActionAsset.FromJson(json);
            }
            catch (Exception e) when (!(e is OutOfMemoryException))
            {
                throw new FormatException("the input actions could not be read: " + e.Message, e);
            }
        }
    }
}

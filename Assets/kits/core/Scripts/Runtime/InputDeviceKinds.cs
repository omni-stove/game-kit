using GameKit.Core;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    public static class InputDeviceKinds
    {
        // TouchStick・TouchButton は画面の操作を Input System の画面上の機器 (パッドなどの形) へ送るので、その機器にこの使い道を付けてタッチと見分ける。
        public const string OnScreenUsage = "GameKitOnScreen";

        public static InputDeviceKind Of(InputAction action, InputDeviceKind fallback)
        {
            return action == null ? fallback : Of(action.activeControl?.device, fallback);
        }

        public static InputDeviceKind Of(InputDevice device, InputDeviceKind fallback)
        {
            if (device == null)
            {
                return fallback;
            }

            // Touchscreen は Pointer から派生しているので、Pointer より先に見る。
            if (device is Touchscreen || IsOnScreen(device))
            {
                return InputDeviceKind.Touch;
            }

            return device is Keyboard || device is Pointer ? InputDeviceKind.KeyboardMouse : InputDeviceKind.Gamepad;
        }

        public static bool IsOnScreen(InputDevice device)
        {
            if (device == null)
            {
                return false;
            }

            foreach (var usage in device.usages)
            {
                // Input System は使い道の名前を大文字小文字を区別せずに比べるので、ここも同じ比べ方にそろえる。
                if (string.Equals(usage.ToString(), OnScreenUsage, System.StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}

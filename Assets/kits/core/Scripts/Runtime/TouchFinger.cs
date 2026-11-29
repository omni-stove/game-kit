using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace GameKit.Runtime
{
    // 触り始めた指を 1 本だけ追う。領域の外へ指を滑らせても離すまでは同じ指を追い、スティックを縁の外まで倒せるようにする。
    public sealed class TouchFinger
    {
        private int _touchId;

        public bool IsHeld => _touchId != 0;

        public Vector2 Position { get; private set; }

        // 押している間は true を返す。contains は画面座標 (左下が 0 の px) の点が触り始めてよい所かを答える。
        public bool Update(Touchscreen screen, Func<Vector2, bool> contains)
        {
            if (contains == null)
            {
                throw new ArgumentNullException(nameof(contains));
            }

            if (screen == null || !screen.added)
            {
                Release();
                return false;
            }

            var touches = screen.touches;
            if (_touchId != 0)
            {
                for (var i = 0; i < touches.Count; i++)
                {
                    if (Follow(touches[i]))
                    {
                        return true;
                    }
                }

                Release();
                return false;
            }

            for (var i = 0; i < touches.Count; i++)
            {
                var touch = touches[i];
                if (!touch.press.wasPressedThisFrame)
                {
                    continue;
                }

                var position = touch.position.ReadValue();
                if (contains(position))
                {
                    return Begin(touch.touchId.ReadValue(), position);
                }
            }

            return false;
        }

        // 入力の状態を流さずに確かめられるよう、指の始まり・動き・離しを直に渡す口も出す。
        public bool Begin(int touchId, Vector2 position)
        {
            if (touchId == 0)
            {
                return false;
            }

            _touchId = touchId;
            Position = position;
            return true;
        }

        public bool Move(int touchId, Vector2 position, bool inProgress)
        {
            if (_touchId == 0 || touchId != _touchId)
            {
                return false;
            }

            if (!inProgress)
            {
                Release();
                return false;
            }

            Position = position;
            return true;
        }

        public void Release()
        {
            _touchId = 0;
            Position = Vector2.zero;
        }

        private bool Follow(TouchControl touch)
        {
            return touch.touchId.ReadValue() == _touchId && Move(_touchId, touch.position.ReadValue(), touch.isInProgress);
        }
    }
}

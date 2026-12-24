using System;
using System.Collections.Generic;
using GameKit.Runtime;
using Platformer.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Platformer.Runtime
{
    // map を探す・確かめる・有効にする・片付けるは KitControls に任せ、ここは platformer のアクション名と Read だけを持つ。
    public sealed class Controls : IDisposable
    {
        public static IReadOnlyList<string> ActionNames => InputActions.All;

        private readonly KitControls _controls;

        public Controls(InputActionAsset actions)
            : this(new KitControls(actions, InputActions.MapName, ActionNames))
        {
        }

        private Controls(KitControls controls)
        {
            _controls = controls;
        }

        public InputActionAsset Actions => _controls.Actions;

        public InputAction Move => _controls.Find(InputActions.Move);

        public InputAction Jump => _controls.Find(InputActions.Jump);

        public InputAction Dash => _controls.Find(InputActions.Dash);

        public InputAction Attack => _controls.Find(InputActions.Attack);

        public InputAction Restart => _controls.Find(InputActions.Restart);

        public InputAction Pause => _controls.Find(InputActions.Pause);

        public bool IsEnabled => _controls.IsEnabled;

        public static InputActionAsset Parse(string json)
        {
            return InputActionsJson.Parse(json);
        }

        public static Controls Load(string json)
        {
            return new Controls(KitControls.Load(json, InputActions.MapName, ActionNames));
        }

        public void Enable()
        {
            _controls.Enable();
        }

        public void Disable()
        {
            _controls.Disable();
        }

        // 押し始めは毎フレーム渡し、固定の刻みが進まないフレームの押し始めは Bootstrap が core の FrameClock で次の刻みへ持ち越す。
        // ジャンプの保持を HeldInput で見るのは、macOS で Shift (ダッシュ) を押すと押しっぱなしのボタンが離されたことになり、可変ジャンプが切れるため。
        public InputFrame Read()
        {
            var move = Move.ReadValue<Vector2>();
            return new InputFrame(
                move.x,
                Jump.WasPressedThisFrame(),
                HeldInput.IsHeld(Jump),
                Dash.WasPressedThisFrame(),
                Attack.WasPressedThisFrame());
        }

        public void Dispose()
        {
            _controls.Dispose();
        }
    }
}

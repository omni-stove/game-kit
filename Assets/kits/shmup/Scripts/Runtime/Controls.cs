using System;
using System.Collections.Generic;
using GameKit.Runtime;
using Shmup.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shmup.Runtime
{
    // map を探す・確かめる・有効にする・片付けるは KitControls に任せ、ここは操作の名前と InputFrame への読み替えだけを持つ。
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

        public InputAction Move => _controls[InputActions.Move];

        public InputAction Focus => _controls[InputActions.Focus];

        public InputAction Shot => _controls[InputActions.Shot];

        public InputAction Bomb => _controls[InputActions.Bomb];

        public InputAction Restart => _controls[InputActions.Restart];

        public InputAction Pause => _controls[InputActions.Pause];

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

        public InputFrame Read()
        {
            return Read(Bomb.WasPressedThisFrame());
        }

        // 低速とショットは HeldInput で見るのは、macOS で Shift を押すと押しっぱなしのボタンが離されたことになるため。
        public InputFrame Read(bool bomb)
        {
            var move = Move.ReadValue<Vector2>();
            return new InputFrame(new System.Numerics.Vector2(move.x, move.y), HeldInput.IsHeld(Focus), HeldInput.IsHeld(Shot), bomb);
        }

        public void Dispose()
        {
            _controls.Dispose();
        }
    }
}

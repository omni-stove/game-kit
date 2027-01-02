using System;
using System.Collections.Generic;
using Brawler.Core;
using GameKit.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Brawler.Runtime
{
    // プロジェクト全体の Input Actions を使わないのは、キットを入れたプロジェクトごとに中身が違い、キットの動きを決められないため。
    public sealed class Controls : IDisposable
    {
        private readonly KitControls _controls;

        public Controls(InputActionAsset actions)
            : this(new KitControls(actions, InputActions.MapName, InputActions.All))
        {
        }

        private Controls(KitControls controls)
        {
            _controls = controls;
        }

        public static IReadOnlyList<string> ActionNames => InputActions.All;

        public InputActionAsset Actions => _controls.Actions;

        public InputAction Move => _controls[InputActions.Move];

        public InputAction Attack => _controls[InputActions.Attack];

        public InputAction Jump => _controls[InputActions.Jump];

        public InputAction Special => _controls[InputActions.Special];

        public InputAction Grab => _controls[InputActions.Grab];

        public InputAction Run => _controls[InputActions.Run];

        public InputAction Restart => _controls[InputActions.Restart];

        public InputAction Pause => _controls[InputActions.Pause];

        public bool IsEnabled => _controls.IsEnabled;

        public static InputActionAsset Parse(string json)
        {
            return InputActionsJson.Parse(json);
        }

        public static Controls Load(string json)
        {
            return new Controls(KitControls.Load(json, InputActions.MapName, InputActions.All));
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
        // 走りを HeldInput で見るのは、macOS で Shift を押すと押しっぱなしのボタンが離されたことになり、走りが切れるため。
        public InputFrame Read()
        {
            var move = Move.ReadValue<Vector2>();
            return new InputFrame(
                move.x,
                move.y,
                HeldInput.IsHeld(Run),
                Jump.WasPressedThisFrame(),
                Attack.WasPressedThisFrame(),
                Grab.WasPressedThisFrame(),
                Special.WasPressedThisFrame());
        }

        public void Dispose()
        {
            _controls.Dispose();
        }
    }
}

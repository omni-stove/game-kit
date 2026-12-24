using System;
using System.Collections.Generic;
using GameKit.Runtime;
using TopDown.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TopDown.Runtime
{
    // map の準備と後片付けは KitControls に任せ、キットはアクションの名前とその読み方 (Read) だけを持つ。
    public sealed class Controls : IDisposable
    {
        public const string MapName = "TopDown";
        public const string MoveAction = "Move";
        public const string DodgeAction = "Dodge";
        public const string AttackAction = "Attack";
        public const string RestartAction = "Restart";
        public const string PauseAction = "Pause";

        // ポーズの間もこのアクションだけは止めないので、設定のメニューに渡すときはマップの名前を付けて渡す。
        public const string PausePath = MapName + "/" + PauseAction;

        public static readonly IReadOnlyList<string> ActionNames = new[] { MoveAction, DodgeAction, AttackAction, RestartAction, PauseAction };

        private readonly KitControls _controls;

        public Controls(InputActionAsset actions)
            : this(new KitControls(actions, MapName, ActionNames))
        {
        }

        private Controls(KitControls controls)
        {
            _controls = controls;
        }

        public InputActionAsset Actions => _controls.Actions;

        public InputAction Move => _controls[MoveAction];

        public InputAction Dodge => _controls[DodgeAction];

        public InputAction Attack => _controls[AttackAction];

        public InputAction Restart => _controls[RestartAction];

        public InputAction Pause => _controls[PauseAction];

        public static Controls Load(string json)
        {
            return new Controls(KitControls.Load(json, MapName, ActionNames));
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
            var move = Move.ReadValue<Vector2>();
            return new InputFrame(new System.Numerics.Vector2(move.x, move.y), Dodge.WasPressedThisFrame(), Attack.WasPressedThisFrame());
        }

        public void Dispose()
        {
            _controls.Dispose();
        }
    }
}

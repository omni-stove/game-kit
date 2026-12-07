using System;
using System.Collections.Generic;
using GameKit.Runtime;
using Rpg.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rpg.Runtime
{
    // フィールドを歩く入力。map の準備と後片付けは KitControls に任せ、ここは読み方とアクションの名前だけを持つ。
    public sealed class Controls : IDisposable
    {
        public const string MapName = "Rpg";
        public const string MoveAction = "Move";
        public const string ConfirmAction = "Confirm";

        // スティックを少し倒しただけで歩き出さないよう、この長さ未満の傾きは押していないとみなす。
        public const float MoveDeadZone = 0.5f;

        public static readonly IReadOnlyList<string> ActionNames = new[] { MoveAction, ConfirmAction };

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

        public InputAction Confirm => _controls[ConfirmAction];

        public static Controls Load(string json)
        {
            return new Controls(KitControls.Load(json, MapName, ActionNames));
        }

        // マスの上を 4 方向にしか歩けないので、斜めの傾きは大きいほうの軸に寄せる。同じ大きさなら横を採る。
        public static FieldDirection? DirectionOf(Vector2 move)
        {
            if (float.IsNaN(move.x) || float.IsNaN(move.y) || move.sqrMagnitude < MoveDeadZone * MoveDeadZone)
            {
                return null;
            }

            if (Mathf.Abs(move.x) >= Mathf.Abs(move.y))
            {
                return move.x > 0f ? FieldDirection.Right : FieldDirection.Left;
            }

            // 画面の上はマップの行の上 (y の小さいほう) にあたる。
            return move.y > 0f ? FieldDirection.Up : FieldDirection.Down;
        }

        public void Enable()
        {
            _controls.Enable();
        }

        public void Disable()
        {
            _controls.Disable();
        }

        public FieldInput Read()
        {
            return new FieldInput(DirectionOf(Move.ReadValue<Vector2>()), Confirm.WasPressedThisFrame());
        }

        public void Dispose()
        {
            _controls.Dispose();
        }
    }
}

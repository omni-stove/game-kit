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

        public static readonly IReadOnlyList<string> ActionNames = new[] { MoveAction, ConfirmAction };

        private readonly KitControls _controls;
        private float _moveDeadZone = FieldSpec.DefaultMoveDeadZone;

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

        // この長さ未満のスティックの傾きは押していないとみなす。ブートストラップがフィールドの JSON の moveDeadZone を入れる。
        public float MoveDeadZone
        {
            get => _moveDeadZone;
            set
            {
                if (!(value >= 0f && value < 1f))
                {
                    throw new ArgumentOutOfRangeException(nameof(value), value, "the move dead zone must be at least 0 and below 1");
                }

                _moveDeadZone = value;
            }
        }

        public static Controls Load(string json)
        {
            return new Controls(KitControls.Load(json, MapName, ActionNames));
        }

        public static FieldDirection? DirectionOf(Vector2 move)
        {
            return DirectionOf(move, FieldSpec.DefaultMoveDeadZone);
        }

        // マスの上を 4 方向にしか歩けないので、斜めの傾きは大きいほうの軸に寄せる。同じ大きさなら横を採る。
        public static FieldDirection? DirectionOf(Vector2 move, float deadZone)
        {
            if (float.IsNaN(move.x) || float.IsNaN(move.y) || move.sqrMagnitude <= 0f || move.sqrMagnitude < deadZone * deadZone)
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
            return new FieldInput(DirectionOf(Move.ReadValue<Vector2>(), _moveDeadZone), Confirm.WasPressedThisFrame());
        }

        public void Dispose()
        {
            _controls.Dispose();
        }
    }
}

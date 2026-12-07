using System;
using System.Collections.Generic;
using GameKit.Samples.Arena.Core;
using GameKit.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Samples.Arena.Runtime
{
    public sealed class Controls : IDisposable
    {
        public const string MapName = "Arena";
        public const string MoveAction = "Move";
        public const string JumpAction = "Jump";
        public const string DashAction = "Dash";
        public const string GunAction = "Gun";
        public const string BombAction = "Bomb";
        public const string PodAction = "Pod";
        public const string RestartAction = "Restart";

        public static readonly IReadOnlyList<string> ActionNames = new[]
        {
            MoveAction, JumpAction, DashAction, GunAction, BombAction, PodAction, RestartAction,
        };

        // 撃つボタンの並び。n 番目のボタンが parts.json の撃つ枠 (fireSlots) の n 番目の枠を撃つ。
        public static readonly IReadOnlyList<string> FireActionNames = new[] { GunAction, BombAction, PodAction };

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

        public InputAction Jump => _controls[JumpAction];

        public InputAction Dash => _controls[DashAction];

        public InputAction Gun => _controls[GunAction];

        public InputAction Bomb => _controls[BombAction];

        public InputAction Pod => _controls[PodAction];

        public InputAction Restart => _controls[RestartAction];

        public static InputActionAsset Parse(string json)
        {
            return InputActionsJson.Parse(json);
        }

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

        // 跳ぶ・ダッシュを押した瞬間でなく押している間で渡すのは、押した刻みの見分けを Robot が持ち、相手の思考と同じ渡し方にするため。
        // 撃つボタンも押している間で渡し、押し続ければ cooldown ごとに撃つ。
        public InputFrame Read()
        {
            var move = Move.ReadValue<Vector2>();
            var fire = 0;
            for (var i = 0; i < FireActionNames.Count; i++)
            {
                if (_controls[FireActionNames[i]].IsPressed())
                {
                    fire |= InputFrame.FireBit(i);
                }
            }

            return new InputFrame(new System.Numerics.Vector2(move.x, move.y), Jump.IsPressed(), Dash.IsPressed(), fire);
        }

        public void Dispose()
        {
            _controls.Dispose();
        }
    }
}

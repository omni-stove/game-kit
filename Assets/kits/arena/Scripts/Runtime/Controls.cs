using System;
using System.Collections.Generic;
using Arena.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Arena.Runtime
{
    // プロジェクト全体の Input Actions を使わないのは、キットを入れたプロジェクトごとに中身が違い、キットの動きを決められないため。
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

        private readonly InputActionMap _map;
        private bool _disposed;

        public Controls(InputActionAsset actions)
        {
            Actions = actions != null ? actions : throw new ArgumentNullException(nameof(actions));
            _map = actions.FindActionMap(MapName, false)
                ?? throw new ArgumentException("the input actions have no map '" + MapName + "'", nameof(actions));
            foreach (var name in ActionNames)
            {
                if (_map.FindAction(name, false) == null)
                {
                    throw new ArgumentException("the map '" + MapName + "' has no action '" + name + "'", nameof(actions));
                }
            }
        }

        public InputActionAsset Actions { get; }

        public InputAction Move => _map.FindAction(MoveAction, true);

        public InputAction Jump => _map.FindAction(JumpAction, true);

        public InputAction Dash => _map.FindAction(DashAction, true);

        public InputAction Gun => _map.FindAction(GunAction, true);

        public InputAction Bomb => _map.FindAction(BombAction, true);

        public InputAction Pod => _map.FindAction(PodAction, true);

        public InputAction Restart => _map.FindAction(RestartAction, true);

        // InputActionAsset.FromJson は形の誤りをいろいろな例外で返すので、読めない入力の定義として FormatException にそろえる。
        // core に Input Actions の JSON を読んで形の誤りを 1 つの例外にそろえる型が無いので、topdown の Controls と同じものをここで持つ。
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

        public static Controls Load(string json)
        {
            var actions = Parse(json);
            try
            {
                return new Controls(actions);
            }
            catch
            {
                Destroy(actions);
                throw;
            }
        }

        public void Enable()
        {
            if (!_disposed)
            {
                _map.Enable();
            }
        }

        public void Disable()
        {
            _map.Disable();
        }

        // 跳ぶ・ダッシュを押した瞬間でなく押している間で渡すのは、押した刻みの見分けを Robot が持ち、相手の思考と同じ渡し方にするため。
        // 撃つボタンも押している間で渡し、押し続ければ cooldown ごとに撃つ。
        public InputFrame Read()
        {
            var move = Move.ReadValue<Vector2>();
            return new InputFrame(
                new System.Numerics.Vector2(move.x, move.y),
                Jump.IsPressed(),
                Dash.IsPressed(),
                Gun.IsPressed(),
                Bomb.IsPressed(),
                Pod.IsPressed());
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            Disable();
            _disposed = true;
            Destroy(Actions);
        }

        private static void Destroy(Object asset)
        {
            if (asset == null)
            {
                return;
            }

            // EditMode のテストでは Destroy が使えないので、Play 中でないときは DestroyImmediate で消す。
            if (Application.isPlaying)
            {
                Object.Destroy(asset);
            }
            else
            {
                Object.DestroyImmediate(asset);
            }
        }
    }
}

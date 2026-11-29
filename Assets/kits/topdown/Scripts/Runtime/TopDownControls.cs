using System;
using System.Collections.Generic;
using TopDown.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace TopDown.Runtime
{
    // プロジェクト全体の Input Actions を使わないのは、キットを入れたプロジェクトごとに中身が違い、キットの動きを決められないため。
    public sealed class TopDownControls : IDisposable
    {
        public const string MapName = "TopDown";
        public const string MoveAction = "Move";
        public const string DodgeAction = "Dodge";
        public const string AttackAction = "Attack";
        public const string RestartAction = "Restart";

        public static readonly IReadOnlyList<string> ActionNames = new[] { MoveAction, DodgeAction, AttackAction, RestartAction };

        private readonly InputActionMap _map;
        private bool _disposed;

        public TopDownControls(InputActionAsset actions)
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

        public InputAction Dodge => _map.FindAction(DodgeAction, true);

        public InputAction Attack => _map.FindAction(AttackAction, true);

        public InputAction Restart => _map.FindAction(RestartAction, true);

        // InputActionAsset.FromJson は形の誤りをいろいろな例外で返すので、読めない入力の定義として FormatException にそろえる。
        // core に Input Actions の JSON を読んで形の誤りを 1 つの例外にそろえる型が無いので、Minimal サンプルの MinimalControls と同じものをここで持つ。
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

        public static TopDownControls Load(string json)
        {
            var actions = Parse(json);
            try
            {
                return new TopDownControls(actions);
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

        public TopDownInput Read()
        {
            var move = Move.ReadValue<Vector2>();
            return new TopDownInput(new System.Numerics.Vector2(move.x, move.y), Dodge.WasPressedThisFrame(), Attack.WasPressedThisFrame());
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

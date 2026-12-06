using System;
using System.Collections.Generic;
using Rpg.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Rpg.Runtime
{
    // プロジェクト全体の Input Actions を使わないのは、キットを入れたプロジェクトごとに中身が違い、キットの動きを決められないため。
    public sealed class Controls : IDisposable
    {
        public const string MapName = "Rpg";
        public const string MoveAction = "Move";
        public const string ConfirmAction = "Confirm";

        // スティックを少し倒しただけで歩き出さないよう、この長さ未満の傾きは押していないとみなす。
        public const float MoveDeadZone = 0.5f;

        public static readonly IReadOnlyList<string> ActionNames = new[] { MoveAction, ConfirmAction };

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

        public InputAction Confirm => _map.FindAction(ConfirmAction, true);

        // InputActionAsset.FromJson は形の誤りをいろいろな例外で返すので、読めない入力の定義として FormatException にそろえる。
        // core に Input Actions の JSON を読んで形の誤りを 1 つの例外にそろえる型が無いので、adv の Adv.Runtime.Controls と同じものをここで持つ。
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
            if (!_disposed)
            {
                _map.Enable();
            }
        }

        public void Disable()
        {
            _map.Disable();
        }

        public FieldInput Read()
        {
            return new FieldInput(DirectionOf(Move.ReadValue<Vector2>()), Confirm.WasPressedThisFrame());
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

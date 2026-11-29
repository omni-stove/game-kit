using System;
using System.Collections.Generic;
using Tactics.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Tactics.Runtime
{
    // プロジェクト全体の Input Actions を使わないのは、キットを入れたプロジェクトごとに中身が違い、キットの動きを決められないため。
    public sealed class TacticsControls : IDisposable
    {
        public const string MapName = "Tactics";
        public const string CursorAction = "Cursor";
        public const string ConfirmAction = "Confirm";
        public const string CancelAction = "Cancel";
        public const string EndTurnAction = "EndTurn";
        public const string RestartAction = "Restart";

        public static readonly IReadOnlyList<string> ActionNames = new[] { CursorAction, ConfirmAction, CancelAction, EndTurnAction, RestartAction };

        private readonly InputActionMap _map;
        private bool _disposed;

        public TacticsControls(InputActionAsset actions, TacticsRulesSpec rules)
        {
            Actions = actions != null ? actions : throw new ArgumentNullException(nameof(actions));
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            _map = actions.FindActionMap(MapName, false)
                ?? throw new ArgumentException("the input actions have no map '" + MapName + "'", nameof(actions));
            foreach (var name in ActionNames)
            {
                if (_map.FindAction(name, false) == null)
                {
                    throw new ArgumentException("the map '" + MapName + "' has no action '" + name + "'", nameof(actions));
                }
            }

            Repeat = new TacticsCursorRepeat(rules);
        }

        public InputActionAsset Actions { get; }

        public TacticsCursorRepeat Repeat { get; }

        public InputAction Cursor => _map.FindAction(CursorAction, true);

        public InputAction Confirm => _map.FindAction(ConfirmAction, true);

        public InputAction Cancel => _map.FindAction(CancelAction, true);

        public InputAction EndTurn => _map.FindAction(EndTurnAction, true);

        public InputAction Restart => _map.FindAction(RestartAction, true);

        // InputActionAsset.FromJson は形の誤りをいろいろな例外で返すので、読めない入力の定義として FormatException にそろえる。
        // core に Input Actions の JSON を読んで形の誤りを 1 つの例外にそろえる型が無いので、topdown の TopDownControls と同じものをここで持つ。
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

        public static TacticsControls Load(string json, TacticsRulesSpec rules)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            var actions = Parse(json);
            try
            {
                return new TacticsControls(actions, rules);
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
            Repeat.Reset();
        }

        // 1 フレームに 1 つだけ返す。ボタンをカーソルより先に見るのは、決めたマスがその同じフレームの移動でずれないようにするため。
        // ボタンが押されたフレームでもリピートを進めるのは、押しっぱなしの間隔がボタンを挟んで伸びないようにするため。
        public TacticsCommand? Read(float deltaSeconds)
        {
            var move = Repeat.Step(Cursor.ReadValue<Vector2>(), deltaSeconds);
            if (Confirm.WasPressedThisFrame())
            {
                return TacticsCommand.Confirm;
            }

            if (Cancel.WasPressedThisFrame())
            {
                return TacticsCommand.Cancel;
            }

            if (EndTurn.WasPressedThisFrame())
            {
                return TacticsCommand.EndTurn;
            }

            return move;
        }

        // TacticsCommand に含めないのは、もう一度遊ぶのは TacticsCommander の外 (決着の後のブートストラップ) が受ける操作で、
        // Enter が決定と同じキーなので、決着の前に決定として読んだ押下で遊び直さないようにするため。
        public bool ReadRestart()
        {
            return Restart.WasPressedThisFrame();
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

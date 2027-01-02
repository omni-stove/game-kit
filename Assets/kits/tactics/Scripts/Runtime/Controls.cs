using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using Tactics.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Tactics.Runtime
{
    public sealed class Controls : IDisposable
    {
        public const string MapName = "Tactics";
        public const string CursorAction = "Cursor";
        public const string ConfirmAction = "Confirm";
        public const string CancelAction = "Cancel";
        public const string EndTurnAction = "EndTurn";
        public const string RestartAction = "Restart";
        public const string PauseAction = KitHostOptions.DefaultPauseActionName;

        public static readonly IReadOnlyList<string> ActionNames = new[] { CursorAction, ConfirmAction, CancelAction, EndTurnAction, RestartAction, PauseAction };

        private readonly KitControls _controls;

        public Controls(InputActionAsset actions, RulesSpec rules)
        {
            if (actions == null)
            {
                throw new ArgumentNullException(nameof(actions));
            }

            Repeat = RepeatFor(rules);
            _controls = new KitControls(actions, MapName, ActionNames);
        }

        private Controls(KitControls controls, RulesSpec rules)
        {
            Repeat = RepeatFor(rules);
            _controls = controls;
        }

        public InputActionAsset Actions => _controls.Actions;

        public HeldRepeat Repeat { get; }

        public InputAction Cursor => _controls[CursorAction];

        public InputAction Confirm => _controls[ConfirmAction];

        public InputAction Cancel => _controls[CancelAction];

        public InputAction EndTurn => _controls[EndTurnAction];

        public InputAction Restart => _controls[RestartAction];

        public InputAction Pause => _controls[PauseAction];

        public static InputActionAsset Parse(string json)
        {
            return InputActionsJson.Parse(json);
        }

        public static Controls Load(string json, RulesSpec rules)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            var controls = KitControls.Load(json, MapName, ActionNames);
            try
            {
                return new Controls(controls, rules);
            }
            catch
            {
                controls.Dispose();
                throw;
            }
        }

        public void Enable()
        {
            _controls.Enable();
        }

        public void Disable()
        {
            _controls.Disable();
            Repeat.Reset();
        }

        // 1 フレームに 1 つだけ返す。ボタンをカーソルより先に見るのは、決めたマスがその同じフレームの移動でずれないようにするため。
        // ボタンが押されたフレームでもリピートを進めるのは、押しっぱなしの間隔がボタンを挟んで伸びないようにするため。
        public Command? Read(float deltaSeconds)
        {
            var move = StepCursor(Repeat, Cursor.ReadValue<Vector2>(), deltaSeconds);
            if (Confirm.WasPressedThisFrame())
            {
                return Command.Confirm;
            }

            if (Cancel.WasPressedThisFrame())
            {
                return Command.Cancel;
            }

            if (EndTurn.WasPressedThisFrame())
            {
                return Command.EndTurn;
            }

            return move;
        }

        public static HeldRepeat RepeatFor(RulesSpec rules)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            return new HeldRepeat(rules.CursorRepeatDelaySeconds, rules.CursorRepeatIntervalSeconds);
        }

        // tilt は上が正。盤の 0 行目は奥 (画面の上) に並ぶので、上に倒したら行の番号を減らす。
        public static Command? StepCursor(HeldRepeat repeat, Vector2 tilt, float deltaSeconds)
        {
            if (repeat == null)
            {
                throw new ArgumentNullException(nameof(repeat));
            }

            return repeat.Step(tilt.x, tilt.y, deltaSeconds) ? Command.Move(repeat.StepX, -repeat.StepY) : (Command?)null;
        }

        // Command に含めないのは、もう一度遊ぶのは Commander の外 (決着の後のブートストラップ) が受ける操作で、
        // Enter が決定と同じキーなので、決着の前に決定として読んだ押下で遊び直さないようにするため。
        public bool ReadRestart()
        {
            return Restart.WasPressedThisFrame();
        }

        // Command に含めないのは、Escape は取り消しと、パッドの Start はやり直しと同じキーで、どちらにするかを盤と決着を見るブートストラップが決めるため。
        public bool ReadPause()
        {
            return Pause.WasPressedThisFrame();
        }

        public void Dispose()
        {
            if (_controls.IsDisposed)
            {
                return;
            }

            Repeat.Reset();
            _controls.Dispose();
        }
    }
}

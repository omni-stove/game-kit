using System;
using GameKit.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    // 振動の出来事の受け方はゲームごとに違うが、モーターへの書き込みはどれも同じなので、書き込みだけをここに持つ。
    public sealed class GamepadMotors
    {
        public const string StopExpired = "expired";
        public const string StopPaused = "paused";
        public const string StopSettingsOff = "settingsOff";
        public const string StopKeyboardMouse = "keyboardMouse";
        public const string StopDisabled = "disabled";

        private readonly UnityEngine.Object _logContext;
        private readonly Func<Gamepad> _currentPad;
        private Gamepad _pad;

        public GamepadMotors(UnityEngine.Object logContext)
            : this(logContext, () => Gamepad.current)
        {
        }

        public GamepadMotors(UnityEngine.Object logContext, Func<Gamepad> currentPad)
        {
            _logContext = logContext;
            _currentPad = currentPad ?? throw new ArgumentNullException(nameof(currentPad));
        }

        public RumbleMotors Applied { get; private set; } = RumbleMotors.Zero;

        public Gamepad Pad => _pad;

        public void Output(RumbleMotors motors, string stopReason)
        {
            var pad = _currentPad();
            if (motors.IsZero)
            {
                if (Applied.IsZero)
                {
                    return;
                }

                SetMotors(_pad, RumbleMotors.Zero);
                _pad = null;
                Applied = RumbleMotors.Zero;
                Debug.Log(RumbleLog.Stopped(stopReason), _logContext);
                return;
            }

            if (pad != _pad && _pad != null)
            {
                SetMotors(_pad, RumbleMotors.Zero);
                Debug.Log(RumbleLog.DeviceChanged(_pad.name, pad != null ? pad.name : null), _logContext);
            }
            else if (pad == _pad && motors.Equals(Applied))
            {
                return;
            }

            SetMotors(pad, motors);
            _pad = pad;
            Applied = motors;
        }

        public void Stop(string stopReason)
        {
            Output(RumbleMotors.Zero, stopReason);
        }

        private static void SetMotors(Gamepad pad, RumbleMotors motors)
        {
            if (pad == null || !pad.added)
            {
                return;
            }

            pad.SetMotorSpeeds(motors.Low, motors.High);
        }
    }
}

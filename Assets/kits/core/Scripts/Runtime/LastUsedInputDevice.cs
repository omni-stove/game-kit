using System;
using GameKit.Core;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    public sealed class LastUsedInputDevice : IDisposable
    {
        private bool _listening;

        public LastUsedInputDevice(InputDeviceKind initial)
        {
            if (!Enum.IsDefined(typeof(InputDeviceKind), initial))
            {
                throw new ArgumentException("initial " + (int)initial + " is not an input device kind", nameof(initial));
            }

            Current = initial;
        }

        public event Action<InputDeviceKind> Changed;

        public InputDeviceKind Current { get; private set; }

        public bool IsListening => _listening;

        // 機器が分からないときは今の機器のままにするので、InputDeviceKinds.Of の fallback に今の機器を渡す。
        public bool Observe(InputDevice device)
        {
            return device != null && Set(InputDeviceKinds.Of(device, Current));
        }

        public bool Observe(InputAction action)
        {
            return action != null && Set(InputDeviceKinds.Of(action, Current));
        }

        // どのボタンが押されたかではなく有効なアクションが動いたかで見るので、ゲームが使わない機器のぶれ (触れていないスティックなど) では変わらない。
        public void Listen()
        {
            if (_listening)
            {
                return;
            }

            InputSystem.onActionChange += OnActionChange;
            _listening = true;
        }

        public void Dispose()
        {
            if (!_listening)
            {
                return;
            }

            InputSystem.onActionChange -= OnActionChange;
            _listening = false;
        }

        private void OnActionChange(object target, InputActionChange change)
        {
            if (change == InputActionChange.ActionPerformed && target is InputAction action)
            {
                Observe(action);
            }
        }

        private bool Set(InputDeviceKind kind)
        {
            if (kind == Current)
            {
                return false;
            }

            Current = kind;
            Changed?.Invoke(kind);
            return true;
        }
    }
}

using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Samples.Minimal
{
    // map を探す・確かめる・有効にする・片付けるは KitControls に任せ、ここはキーの割り当ての保存と付け替えだけを持つ。
    public sealed class MinimalControls : IDisposable
    {
        // シューターの割り当て (Shooter.InputBindingOverrides) と別のキーにし、同じプロジェクトでも互いの上書きを読まないようにする。
        public const string DefaultBindingsKey = "GameKit.Minimal.InputBindingOverrides";

        public const string LogTag = "[Minimal]";

        public const string MapName = "Minimal";
        public const string MoveAction = "Move";
        public const string JumpAction = "Jump";
        public const string AttackAction = "Attack";
        public const string RestartAction = "Restart";
        public const string LanguageAction = "Language";
        public const string RebindAction = "Rebind";
        public const string ResetBindingsAction = "ResetBindings";
        public const string MuteAction = "Mute";
        public const string AcceptAction = "Accept";
        public const string DeclineAction = "Decline";
        public const string ResumeAction = "Resume";
        public const string ColorVisionAction = "ColorVision";
        public const string SkipEventAction = "SkipEvent";
        public const string EquipAction = "Equip";
        public const string CraftAction = "Craft";
        public const string DestinationAction = "Destination";
        public const string TravelAction = "Travel";
        public const string AdvanceAction = "Advance";
        public const string AutoAdvanceAction = "AutoAdvance";
        public const string SkipReadAction = "SkipRead";
        public const string SkipAllAction = "SkipAll";

        public const string KeyboardGroup = "Keyboard";
        public const string GamepadGroup = "Gamepad";
        public const string TouchGroup = "Touch";
        public const string CancelRebindPath = "<Keyboard>/escape";

        public static readonly IReadOnlyList<string> ActionNames = new[]
        {
            MoveAction,
            JumpAction,
            AttackAction,
            RestartAction,
            LanguageAction,
            RebindAction,
            ResetBindingsAction,
            MuteAction,
            AcceptAction,
            DeclineAction,
            ResumeAction,
            ColorVisionAction,
            SkipEventAction,
            EquipAction,
            CraftAction,
            DestinationAction,
            TravelAction,
            AdvanceAction,
            AutoAdvanceAction,
            SkipReadAction,
            SkipAllAction,
        };

        private readonly KitControls _controls;
        private InputActionRebindingExtensions.RebindingOperation _rebinding;
        private Action<bool> _rebindDone;
        private bool _disposed;

        // actions はこれが持ち、Dispose で消す。
        public MinimalControls(InputActionAsset actions, InputBindingOverridesStore store)
        {
            if (actions == null)
            {
                throw new ArgumentNullException(nameof(actions));
            }

            Store = store ?? throw new ArgumentNullException(nameof(store));
            _controls = new KitControls(actions, MapName, ActionNames);
            if (KeyboardBindingIndex(Attack) < 0)
            {
                throw new ArgumentException("'" + AttackAction + "' has no binding in the '" + KeyboardGroup + "' group to rebind", nameof(actions));
            }
        }

        public event Action BindingsChanged;

        public InputActionAsset Actions => _controls.Actions;

        public KitControls Kit => _controls;

        public InputBindingOverridesStore Store { get; }

        public InputAction Move => _controls[MoveAction];

        public InputAction Jump => _controls[JumpAction];

        public InputAction Attack => _controls[AttackAction];

        public InputAction Restart => _controls[RestartAction];

        public InputAction Language => _controls[LanguageAction];

        public InputAction Rebind => _controls[RebindAction];

        public InputAction ResetBindings => _controls[ResetBindingsAction];

        public InputAction Mute => _controls[MuteAction];

        public InputAction Accept => _controls[AcceptAction];

        public InputAction Decline => _controls[DeclineAction];

        public InputAction Resume => _controls[ResumeAction];

        public InputAction ColorVision => _controls[ColorVisionAction];

        // ブートストラップでは読まず、StoryCutsceneDirector に渡して読ませる。カメラを早送りしてから飛ばす順を部品に任せるため。
        public InputAction SkipEvent => _controls[SkipEventAction];

        public InputAction Advance => _controls[AdvanceAction];

        public InputAction AutoAdvance => _controls[AutoAdvanceAction];

        public InputAction SkipRead => _controls[SkipReadAction];

        public InputAction SkipAll => _controls[SkipAllAction];

        public InputAction Equip => _controls[EquipAction];

        public InputAction Craft => _controls[CraftAction];

        public InputAction Destination => _controls[DestinationAction];

        public InputAction Travel => _controls[TravelAction];

        public bool IsRebinding => _rebinding != null;

        public static InputActionAsset Parse(string json)
        {
            return InputActionsJson.Parse(json);
        }

        public static MinimalControls Load(string json, string bindingsKey = DefaultBindingsKey)
        {
            var actions = Parse(json);
            try
            {
                var controls = new MinimalControls(actions, new InputBindingOverridesStore(bindingsKey));
                controls.Store.Load(actions);
                return controls;
            }
            catch
            {
                UnityObjects.DestroySafely(actions);
                throw;
            }
        }

        public void Enable()
        {
            if (!_disposed)
            {
                _controls.Enable();
            }
        }

        public void Disable()
        {
            CancelRebind();
            _controls.Disable();
        }

        public MinimalInput Read()
        {
            if (IsRebinding)
            {
                return MinimalInput.None;
            }

            var move = Move.ReadValue<Vector2>();
            return new MinimalInput(new System.Numerics.Vector2(move.x, move.y), Jump.WasPressedThisFrame(), Attack.WasPressedThisFrame());
        }

        public static int KeyboardBindingIndex(InputAction action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            var mask = InputBinding.MaskByGroup(KeyboardGroup);
            var bindings = action.bindings;
            for (var i = 0; i < bindings.Count; i++)
            {
                if (!bindings[i].isComposite && !bindings[i].isPartOfComposite && mask.Matches(bindings[i]))
                {
                    return i;
                }
            }

            return -1;
        }

        public string DisplayOf(InputAction action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            return action.GetBindingDisplayString(InputBinding.MaskByGroup(KeyboardGroup));
        }

        public static string GroupOf(InputDeviceKind device)
        {
            switch (device)
            {
                case InputDeviceKind.KeyboardMouse:
                    return KeyboardGroup;
                case InputDeviceKind.Gamepad:
                    return GamepadGroup;
                // サンプルの割り当てに Touch の組は無いので名前は空になり、MinimalButtonHints が割り当ての名前を出す。
                case InputDeviceKind.Touch:
                    return TouchGroup;
                default:
                    throw new ArgumentOutOfRangeException(nameof(device), device, "not an input device kind");
            }
        }

        public string DisplayOf(InputAction action, InputDeviceKind device)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            return action.GetBindingDisplayString(InputBinding.MaskByGroup(GroupOf(device)));
        }

        public void StartRebind(Action<bool> done = null)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(MinimalControls));
            }

            if (IsRebinding)
            {
                return;
            }

            var attack = Attack;
            var index = KeyboardBindingIndex(attack);
            _rebindDone = done;

            // 動いているアクションは割り当てを替えられないので、選ぶ間だけ止める。
            attack.Disable();
            _rebinding = attack.PerformInteractiveRebinding(index)
                .WithControlsExcluding("<Pointer>/position")
                .WithControlsExcluding("<Pointer>/delta")
                .WithCancelingThrough(CancelRebindPath)
                .OnComplete(_ => FinishRebind(true))
                .OnCancel(_ => FinishRebind(false))
                .Start();
        }

        public void CancelRebind()
        {
            _rebinding?.Cancel();
        }

        public void RestoreDefaultBindings()
        {
            CancelRebind();
            Actions.RemoveAllBindingOverrides();
            Store.Delete();
            BindingsChanged?.Invoke();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            Disable();
            _disposed = true;
            _controls.Dispose();
        }

        private void FinishRebind(bool changed)
        {
            var operation = _rebinding;
            _rebinding = null;
            operation?.Dispose();
            if (!_disposed && _controls.IsEnabled)
            {
                Attack.Enable();
            }

            if (changed)
            {
                Store.Save(Actions);
                Debug.Log($"{LogTag} '{AttackAction}' is now '{DisplayOf(Attack)}'; saved to '{Store.Key}'");
                BindingsChanged?.Invoke();
            }

            var done = _rebindDone;
            _rebindDone = null;
            done?.Invoke(changed);
        }
    }
}

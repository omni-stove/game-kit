using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace GameKit.Samples.Minimal
{
    // プロジェクト全体の Input Actions を使わないのは、core だけを入れたプロジェクトでは中身がゲームごとに違い、サンプルの動きを決められないため。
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

        private readonly InputActionMap _map;
        private InputActionRebindingExtensions.RebindingOperation _rebinding;
        private Action<bool> _rebindDone;
        private bool _disposed;

        public MinimalControls(InputActionAsset actions, InputBindingOverridesStore store)
        {
            Actions = actions != null ? actions : throw new ArgumentNullException(nameof(actions));
            Store = store ?? throw new ArgumentNullException(nameof(store));
            _map = actions.FindActionMap(MapName, false)
                ?? throw new ArgumentException("the input actions have no map '" + MapName + "'", nameof(actions));
            foreach (var name in ActionNames)
            {
                if (_map.FindAction(name, false) == null)
                {
                    throw new ArgumentException("the map '" + MapName + "' has no action '" + name + "'", nameof(actions));
                }
            }

            if (KeyboardBindingIndex(Attack) < 0)
            {
                throw new ArgumentException("'" + AttackAction + "' has no binding in the '" + KeyboardGroup + "' group to rebind", nameof(actions));
            }
        }

        public event Action BindingsChanged;

        public InputActionAsset Actions { get; }

        public InputBindingOverridesStore Store { get; }

        public InputAction Move => _map.FindAction(MoveAction, true);

        public InputAction Jump => _map.FindAction(JumpAction, true);

        public InputAction Attack => _map.FindAction(AttackAction, true);

        public InputAction Restart => _map.FindAction(RestartAction, true);

        public InputAction Language => _map.FindAction(LanguageAction, true);

        public InputAction Rebind => _map.FindAction(RebindAction, true);

        public InputAction ResetBindings => _map.FindAction(ResetBindingsAction, true);

        public InputAction Mute => _map.FindAction(MuteAction, true);

        public InputAction Accept => _map.FindAction(AcceptAction, true);

        public InputAction Decline => _map.FindAction(DeclineAction, true);

        public InputAction Resume => _map.FindAction(ResumeAction, true);

        public InputAction ColorVision => _map.FindAction(ColorVisionAction, true);

        // ブートストラップでは読まず、StoryCutsceneDirector に渡して読ませる。カメラを早送りしてから飛ばす順を部品に任せるため。
        public InputAction SkipEvent => _map.FindAction(SkipEventAction, true);

        public InputAction Advance => _map.FindAction(AdvanceAction, true);

        public InputAction AutoAdvance => _map.FindAction(AutoAdvanceAction, true);

        public InputAction SkipRead => _map.FindAction(SkipReadAction, true);

        public InputAction SkipAll => _map.FindAction(SkipAllAction, true);

        public InputAction Equip => _map.FindAction(EquipAction, true);

        public InputAction Craft => _map.FindAction(CraftAction, true);

        public InputAction Destination => _map.FindAction(DestinationAction, true);

        public InputAction Travel => _map.FindAction(TravelAction, true);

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
            CancelRebind();
            _map.Disable();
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
            Destroy(Actions);
        }

        private void FinishRebind(bool changed)
        {
            var operation = _rebinding;
            _rebinding = null;
            operation?.Dispose();
            if (!_disposed && _map.enabled)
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

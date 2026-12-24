using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    public sealed class PlayerBindings : IDisposable, ISettingsMenuBindings
    {
        public const string LogTag = "[Input]";

        public const string KeyboardMouseGroup = InputKeyLabels.KeyboardMouseGroup;

        public const string GamepadGroup = InputKeyLabels.GamepadGroup;

        public const string TouchGroup = InputKeyLabels.TouchGroup;

        public const string KeyboardCancelPath = "<Keyboard>/escape";

        public const string GamepadCancelPath = "<Gamepad>/start";

        // 指を離すときに隣のキーへ触れたなど、ほぼ同時に来たほかの候補を比べるための待ち。
        private const float MatchWaitSeconds = 0.1f;

        private static readonly string[] _keyboardMousePaths = { "<Keyboard>", "<Mouse>" };

        // 動かしただけで反応する軸と、どのキーでも押される合成のボタンは割り当てにしない。
        private static readonly string[] _keyboardMouseExcluded =
        {
            "<Keyboard>/anyKey", "<Mouse>/position", "<Mouse>/delta", "<Mouse>/press", "<Pointer>/position", "<Pointer>/delta", "<Pointer>/press",
        };

        private static readonly string[] _gamepadPaths = { "<Gamepad>" };

        // スティックの方向は少し倒れているだけでも拾い、メニューを動かすつもりの入力が割り当てになりやすい。
        private static readonly string[] _gamepadExcluded = { "<Gamepad>/leftStick", "<Gamepad>/rightStick" };

        private static readonly RebindSlot[] _noSlots = Array.Empty<RebindSlot>();

        // ゲームの組み立てが Configure で渡す。ドメインの再読み込みを切っていても、組み立てが入れ直すまで同じ値でよいので Play の開始では戻さない。
        private static PlayerBindingsOptions _options = PlayerBindingsOptions.Default;

        // ドメインの再読み込みを切っているので、Play の開始時に ResetOnPlay で戻す。
        private static int _capturing;
        private static int _lastCaptureEndFrame = int.MinValue;

        private readonly InputActionAsset _asset;
        private readonly InputActionMap _map;
        private readonly KeySharingSpec _sharing;
        private readonly IReadOnlyList<RebindSlot> _slots;

        private InputActionRebindingExtensions.RebindingOperation _operation;
        private RebindSlot _rebindingSlot;
        private Action<RebindResult> _finished;
        private string _previousOverridePath;
        private string _previousPath;
        private bool _reenableAfterRebind;

        public PlayerBindings(InputActionAsset asset)
            : this(asset, _options, KeySharing.Spec)
        {
        }

        public PlayerBindings(InputActionAsset asset, KeySharingSpec sharing)
            : this(asset, _options, sharing)
        {
        }

        public PlayerBindings(InputActionAsset asset, PlayerBindingsOptions options, KeySharingSpec sharing)
        {
            if (asset == null)
            {
                throw new ArgumentNullException(nameof(asset));
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (sharing == null)
            {
                throw new ArgumentNullException(nameof(sharing));
            }

            var map = asset.FindActionMap(options.MapName);
            if (map == null)
            {
                throw new ArgumentException($"Input Actions '{asset.name}' has no '{options.MapName}' action map", nameof(asset));
            }

            _asset = asset;
            _map = map;
            _sharing = sharing;
            _slots = options.Slots ?? SlotsOf(map);
        }

        public static PlayerBindingsOptions Options => _options;

        public static string MapName => _options.MapName;

        // ゲームが並べた割り当て。並べていなければ空で、そのときはアクションマップから組んだ RebindSlots を使う。
        public static IReadOnlyList<RebindSlot> Slots => _options.Slots ?? _noSlots;

        // 待ち終えた直後 (同じかその次のフレーム) も true にするのは、取り消しに押した Esc / Start でポーズ画面や設定画面まで閉じないようにするため。
        public static bool IsCapturingInput =>
            _capturing > 0
            || (Application.isPlaying && _lastCaptureEndFrame != int.MinValue && Time.frameCount - _lastCaptureEndFrame <= 1);

        public InputActionAsset Asset => _asset;

        public InputActionMap Map => _map;

        public KeySharingSpec Sharing => _sharing;

        // 設定画面に行として並べる割り当て。
        public IReadOnlyList<RebindSlot> RebindSlots => _slots;

        public bool IsRebinding => _operation != null;

        public RebindSlot? RebindingSlot => _operation != null ? _rebindingSlot : (RebindSlot?)null;

        public bool HasOverrides
        {
            get
            {
                foreach (var binding in _map.bindings)
                {
                    if (binding.overridePath != null)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public static void Configure(PlayerBindingsOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        public static string GroupOf(InputDeviceKind device)
        {
            return InputKeyLabels.GroupOf(device);
        }

        // キーボード・マウスは合成の部品 (Move の up など) ごとに 1 行、ほかは 1 つ目の割り当てを 1 行にする。
        public static IReadOnlyList<RebindSlot> SlotsOf(InputActionMap map)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            var slots = new List<RebindSlot>();
            foreach (var action in map.actions)
            {
                foreach (var device in new[] { InputDeviceKind.KeyboardMouse, InputDeviceKind.Gamepad })
                {
                    var mask = InputBinding.MaskByGroup(GroupOf(device));
                    var bindings = action.bindings;
                    var addedButton = false;
                    for (var i = 0; i < bindings.Count; i++)
                    {
                        var binding = bindings[i];
                        if (binding.isComposite || !mask.Matches(binding))
                        {
                            continue;
                        }

                        RebindSlot slot;
                        if (binding.isPartOfComposite)
                        {
                            if (device != InputDeviceKind.KeyboardMouse || string.IsNullOrEmpty(binding.name))
                            {
                                continue;
                            }

                            slot = new RebindSlot(action.name, device, binding.name);
                        }
                        else
                        {
                            if (addedButton)
                            {
                                continue;
                            }

                            addedButton = true;
                            slot = new RebindSlot(action.name, device);
                        }

                        if (!slots.Contains(slot))
                        {
                            slots.Add(slot);
                        }
                    }
                }
            }

            return slots.AsReadOnly();
        }

        public int BindingIndexOf(RebindSlot slot)
        {
            var action = _map.FindAction(slot.ActionName);
            return action != null ? BindingIndexOf(action, slot) : -1;
        }

        public bool Has(RebindSlot slot)
        {
            return BindingIndexOf(slot) >= 0;
        }

        public string PathOf(RebindSlot slot)
        {
            var action = _map.FindAction(slot.ActionName);
            var index = action != null ? BindingIndexOf(action, slot) : -1;
            return index >= 0 ? action.bindings[index].effectivePath : null;
        }

        public bool IsOverridden(RebindSlot slot)
        {
            return OverridePathOf(slot) != null;
        }

        public string OverridePathOf(RebindSlot slot)
        {
            var action = _map.FindAction(slot.ActionName);
            var index = action != null ? BindingIndexOf(action, slot) : -1;
            return index >= 0 ? action.bindings[index].overridePath : null;
        }

        public string DisplayOf(RebindSlot slot)
        {
            var action = _map.FindAction(slot.ActionName);
            var index = action != null ? BindingIndexOf(action, slot) : -1;
            if (index < 0)
            {
                return string.Empty;
            }

            var display = action.GetBindingDisplayString(index);
            return string.IsNullOrEmpty(display) ? action.bindings[index].effectivePath ?? string.Empty : display;
        }

        public IReadOnlyList<BindingConflict> FindConflicts(RebindSlot slot)
        {
            return FindConflicts(slot, PathOf(slot));
        }

        public IReadOnlyList<BindingConflict> FindConflicts(RebindSlot slot, string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return Array.Empty<BindingConflict>();
            }

            var slotAction = _map.FindAction(slot.ActionName);
            var slotIndex = slotAction != null ? BindingIndexOf(slotAction, slot) : -1;
            var conflicts = new List<BindingConflict>();
            foreach (var action in _map.actions)
            {
                var bindings = action.bindings;
                for (var i = 0; i < bindings.Count; i++)
                {
                    var binding = bindings[i];
                    if (binding.isComposite || (action == slotAction && i == slotIndex) || _sharing.Allows(slot.ActionName, action.name))
                    {
                        continue;
                    }

                    if (!string.Equals(binding.effectivePath, path, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var part = binding.isPartOfComposite ? binding.name : null;
                    conflicts.Add(new BindingConflict(action.name, part, i));
                }
            }

            return conflicts;
        }

        public void ApplyOverride(RebindSlot slot, string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("path must not be empty", nameof(path));
            }

            var action = RequireAction(slot, out var index);
            action.ApplyBindingOverride(index, path);
        }

        public void RestoreOverride(RebindSlot slot, string overridePath)
        {
            var action = RequireAction(slot, out var index);
            if (overridePath == null)
            {
                action.RemoveBindingOverride(index);
            }
            else
            {
                action.ApplyBindingOverride(index, overridePath);
            }
        }

        public void ResetAll()
        {
            CancelRebind();
            _map.RemoveAllBindingOverrides();
        }

        // スティックも含め、ゲームパッドの割り当てを持つすべてのアクションへ書く。返すのは変えた割り当ての数。
        public int ApplyGamepadLayout(GamepadLayout layout, GamepadSwap swap)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            if (swap == null)
            {
                throw new ArgumentNullException(nameof(swap));
            }

            CancelRebind();
            foreach (var placed in layout.Bindings)
            {
                var named = _map.FindAction(placed.Action);
                if (named == null || GamepadIndexOf(named) < 0)
                {
                    Debug.LogWarning(GamepadLayoutLog.UnknownAction(layout.Id, placed.Action));
                }
            }

            var changed = 0;
            foreach (var action in _map.actions)
            {
                var index = GamepadIndexOf(action);
                if (index < 0)
                {
                    continue;
                }

                var binding = action.bindings[index];
                var target = GamepadLayoutSpec.PathFor(layout, swap, action.name, binding.path);
                if (string.Equals(binding.effectivePath ?? string.Empty, target, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                // ApplyBindingOverride は interaction と processor の上書きもまとめて置き換えるので、スティックの遊びの上書きなどを写して残す。
                action.ApplyBindingOverride(index, new InputBinding
                {
                    overridePath = string.Equals(binding.path ?? string.Empty, target, StringComparison.OrdinalIgnoreCase) ? null : target,
                    overrideInteractions = binding.overrideInteractions,
                    overrideProcessors = binding.overrideProcessors,
                });
                changed++;
            }

            Debug.Log(GamepadLayoutLog.Applied(layout.Id, swap.Id, changed));
            return changed;
        }

        public bool UsesGamepadLayout(GamepadLayout layout, GamepadSwap swap)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            if (swap == null)
            {
                throw new ArgumentNullException(nameof(swap));
            }

            foreach (var action in _map.actions)
            {
                var index = GamepadIndexOf(action);
                if (index < 0)
                {
                    continue;
                }

                var binding = action.bindings[index];
                var target = GamepadLayoutSpec.PathFor(layout, swap, action.name, binding.path);
                if (!string.Equals(binding.effectivePath ?? string.Empty, target, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }

        // どれにも当たらない (プレイヤーが 1 つずつ変えた) ときは false を返し、layout と swap は null にする。
        public bool TryFindGamepadLayout(GamepadLayoutSpec spec, out GamepadLayout layout, out GamepadSwap swap)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            foreach (var candidate in spec.Layouts)
            {
                foreach (var candidateSwap in spec.Swaps)
                {
                    if (UsesGamepadLayout(candidate, candidateSwap))
                    {
                        layout = candidate;
                        swap = candidateSwap;
                        return true;
                    }
                }
            }

            layout = null;
            swap = null;
            return false;
        }

        private static int GamepadIndexOf(InputAction action)
        {
            return BindingIndexOf(action, new RebindSlot(action.name, InputDeviceKind.Gamepad));
        }

        // 有効なアクションは割り当てを変えられないので、待つ間だけ無効にし、終わったら有効に戻す。
        public bool StartRebind(RebindSlot slot, Action<RebindResult> finished)
        {
            if (finished == null)
            {
                throw new ArgumentNullException(nameof(finished));
            }

            if (_operation != null)
            {
                return false;
            }

            var action = RequireAction(slot, out var index);
            var binding = action.bindings[index];
            _rebindingSlot = slot;
            _finished = finished;
            _previousOverridePath = binding.overridePath;
            _previousPath = binding.effectivePath;
            _reenableAfterRebind = action.enabled;
            if (_reenableAfterRebind)
            {
                action.Disable();
            }

            var cancelPath = slot.Device == InputDeviceKind.Gamepad ? GamepadCancelPath : KeyboardCancelPath;
            var operation = action.PerformInteractiveRebinding(index)
                .WithCancelingThrough(cancelPath)
                .WithMatchingEventsBeingSuppressed()
                .OnMatchWaitForAnother(MatchWaitSeconds);

            foreach (var path in slot.Device == InputDeviceKind.Gamepad ? _gamepadPaths : _keyboardMousePaths)
            {
                operation.WithControlsHavingToMatchPath(path);
            }

            foreach (var path in slot.Device == InputDeviceKind.Gamepad ? _gamepadExcluded : _keyboardMouseExcluded)
            {
                operation.WithControlsExcluding(path);
            }

            operation.OnComplete(op => Finish(op, action, index, true));
            operation.OnCancel(op => Finish(op, action, index, false));

            _operation = operation;
            _capturing++;
            try
            {
                operation.Start();
            }
            catch
            {
                _operation = null;
                _finished = null;
                _capturing = Math.Max(0, _capturing - 1);
                operation.Dispose();
                if (_reenableAfterRebind && !action.enabled)
                {
                    action.Enable();
                }

                throw;
            }

            Debug.Log($"{LogTag} waiting for a new input for {slot} (now {_previousPath}, cancel with {cancelPath})");
            return true;
        }

        public void CancelRebind()
        {
            _operation?.Cancel();
        }

        public void Dispose()
        {
            CancelRebind();
        }

        private void Finish(InputActionRebindingExtensions.RebindingOperation operation, InputAction action, int index, bool completed)
        {
            if (!ReferenceEquals(operation, _operation))
            {
                return;
            }

            var slot = _rebindingSlot;
            var finished = _finished;
            _operation = null;
            _finished = null;
            _capturing = Math.Max(0, _capturing - 1);
            _lastCaptureEndFrame = Time.frameCount;

            if (_reenableAfterRebind && !action.enabled)
            {
                action.Enable();
            }

            var path = action.bindings[index].effectivePath;
            var conflicts = completed ? FindConflicts(slot, path) : Array.Empty<BindingConflict>();
            var result = new RebindResult(slot, completed, _previousOverridePath, _previousPath, path, conflicts);
            operation.Dispose();

            if (!completed)
            {
                Debug.Log($"{LogTag} kept {slot} on {path} (cancelled)");
            }
            else if (conflicts.Count == 0)
            {
                Debug.Log($"{LogTag} rebound {slot} {_previousPath} -> {path}");
            }
            else
            {
                Debug.LogWarning($"{LogTag} rebound {slot} {_previousPath} -> {path}, which is also used by {string.Join(", ", conflicts)}");
            }

            try
            {
                finished?.Invoke(result);
            }
            catch (Exception e)
            {
                Debug.LogError($"{LogTag} a rebind handler threw: {e.Message}");
                Debug.LogException(e);
            }
        }

        private InputAction RequireAction(RebindSlot slot, out int index)
        {
            var action = _map.FindAction(slot.ActionName);
            index = action != null ? BindingIndexOf(action, slot) : -1;
            if (index < 0)
            {
                throw new ArgumentException($"Input Actions '{_asset.name}' has no binding for {slot}", nameof(slot));
            }

            return action;
        }

        private static int BindingIndexOf(InputAction action, RebindSlot slot)
        {
            var mask = InputBinding.MaskByGroup(GroupOf(slot.Device));
            var bindings = action.bindings;
            for (var i = 0; i < bindings.Count; i++)
            {
                var binding = bindings[i];
                if (binding.isComposite || !mask.Matches(binding))
                {
                    continue;
                }

                if (slot.Part == null)
                {
                    if (!binding.isPartOfComposite)
                    {
                        return i;
                    }
                }
                else if (binding.isPartOfComposite && string.Equals(binding.name, slot.Part, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return -1;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            _capturing = 0;
            _lastCaptureEndFrame = int.MinValue;
        }
    }
}

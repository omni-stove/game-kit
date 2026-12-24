using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 値は写しを変えて ValueChanged で知らせるだけにし、効かせるのと保存は Runtime の SettingsMenuHost に任せる。Core からは音の出力や PlayerPrefs に触れないため。
    public sealed class SettingsMenu
    {
        private static readonly IReadOnlyList<BindingConflict> _noConflicts = Array.Empty<BindingConflict>();

        private readonly List<Frame> _frames = new List<Frame>();
        private readonly List<SettingsMenuItem> _items = new List<SettingsMenuItem>();
        private readonly ISettingsMenuBindings _bindings;

        private SettingsMenuSaveParts _unsaved;
        private SettingsMenuItem _awaiting;

        // bindings は null でよく、そのときは割り当ての一覧を空にし、割り当てを既定に戻す操作は何もしない。
        public SettingsMenu(
            SettingsMenuSpec spec,
            VolumeSettings volume,
            VolumeSettings volumeDefaults,
            ControlSettings controls,
            ControlSettings controlDefaults,
            ISettingsMenuBindings bindings = null)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Volume = volume ?? throw new ArgumentNullException(nameof(volume));
            VolumeDefaults = volumeDefaults ?? throw new ArgumentNullException(nameof(volumeDefaults));
            Controls = controls ?? throw new ArgumentNullException(nameof(controls));
            ControlDefaults = controlDefaults ?? throw new ArgumentNullException(nameof(controlDefaults));
            _bindings = bindings;
        }

        public event Action Opened;

        public event Action Closed;

        public event Action<SettingsMenuPage, SettingsMenuPage> PageChanged;

        public event Action<SettingsMenuItem> ValueChanged;

        // 変えるたびに保存せずページを出るときにまとめるのは、つまみを動かす間に毎回ディスクへ書かないため。
        public event Action<SettingsMenuSaveParts> SaveRequested;

        public SettingsMenuSpec Spec { get; }

        public ISettingsMenuBindings Bindings => _bindings;

        public VolumeSettings Volume { get; private set; }

        public ControlSettings Controls { get; private set; }

        public VolumeSettings VolumeDefaults { get; }

        public ControlSettings ControlDefaults { get; }

        public bool IsOpen => _frames.Count > 0;

        public SettingsMenuPage? Page => IsOpen ? Top.Page : (SettingsMenuPage?)null;

        public int Depth => _frames.Count;

        public IReadOnlyList<SettingsMenuItem> Items => _items;

        public int Focus => IsOpen ? Top.Focus : MenuFocus.None;

        public SettingsMenuItem FocusedItem
        {
            get
            {
                var focus = Focus;
                return focus >= 0 && focus < _items.Count ? _items[focus] : null;
            }
        }

        public bool IsAwaitingBinding => _awaiting != null;

        public RebindSlot? AwaitingSlot => _awaiting?.Slot;

        public RebindResult LastRebind { get; private set; }

        public SettingsMenuSaveParts Unsaved => _unsaved;

        private Frame Top => _frames[_frames.Count - 1];

        public static SettingsMenuSaveParts PartOf(SettingsMenuItemKind kind)
        {
            switch (kind)
            {
                case SettingsMenuItemKind.Volume:
                case SettingsMenuItemKind.Mute:
                    return SettingsMenuSaveParts.Volume;
                case SettingsMenuItemKind.Control:
                case SettingsMenuItemKind.Accessibility:
                case SettingsMenuItemKind.Toggle:
                    return SettingsMenuSaveParts.Controls;
                case SettingsMenuItemKind.Binding:
                case SettingsMenuItemKind.Bindings:
                    return SettingsMenuSaveParts.Bindings;
                default:
                    return SettingsMenuSaveParts.None;
            }
        }

        // 閉じている間だけ受け付けるのは、開いている途中で写しを替えると、まだ保存していない変更が消えるため。
        public void Load(VolumeSettings volume, ControlSettings controls)
        {
            if (IsOpen)
            {
                throw new InvalidOperationException("the settings cannot be reloaded while the menu is open");
            }

            Volume = volume ?? throw new ArgumentNullException(nameof(volume));
            Controls = controls ?? throw new ArgumentNullException(nameof(controls));
        }

        public bool Open()
        {
            if (IsOpen)
            {
                return false;
            }

            _frames.Add(new Frame(SettingsMenuPage.Pause));
            Enter();
            Opened?.Invoke();
            return true;
        }

        public bool Close()
        {
            if (!IsOpen)
            {
                return false;
            }

            CancelRebind();
            Flush();
            _frames.Clear();
            _items.Clear();
            Closed?.Invoke();
            return true;
        }

        public bool OpenPage(SettingsMenuPage page)
        {
            SpecGuard.Defined(page, nameof(page));
            if (!IsOpen || IsAwaitingBinding || Top.Page == page)
            {
                return false;
            }

            var from = Top.Page;
            Flush();
            _frames.Add(new Frame(page));
            Enter();
            PageChanged?.Invoke(from, page);
            return true;
        }

        public bool Back()
        {
            if (!IsOpen || IsAwaitingBinding)
            {
                return false;
            }

            if (_frames.Count == 1)
            {
                return Close();
            }

            var from = Top.Page;
            Flush();
            _frames.RemoveAt(_frames.Count - 1);
            Enter();
            PageChanged?.Invoke(from, Top.Page);
            return true;
        }

        public bool Move(int step)
        {
            if (!IsOpen || IsAwaitingBinding || _items.Count == 0)
            {
                return false;
            }

            var next = MenuFocus.Move(Top.Focus, step, _items.Count);
            if (next == Top.Focus)
            {
                return false;
            }

            Top.Focus = next;
            return true;
        }

        public bool Select(int index)
        {
            if (!IsOpen || IsAwaitingBinding || index < 0 || index >= _items.Count || index == Top.Focus)
            {
                return false;
            }

            Top.Focus = index;
            return true;
        }

        // On/Off を向きで決めて反転させないのは、端で押し続けても値が行き来しないよう、増減の項目と同じく端で止めるため。
        public bool Adjust(int direction)
        {
            var item = FocusedItem;
            if (direction == 0 || item == null || IsAwaitingBinding)
            {
                return false;
            }

            var sign = direction > 0 ? 1 : -1;
            if (item.IsSwitch)
            {
                return SetSwitch(item, sign > 0);
            }

            if (!item.IsValue)
            {
                return false;
            }

            var range = RangeOf(item);
            return SetValue(item, range.Clamp((long)ValueOf(item) + ((long)item.Step * sign)));
        }

        public SettingsMenuDecision Decide()
        {
            var item = FocusedItem;
            if (item == null || IsAwaitingBinding)
            {
                return SettingsMenuDecision.None;
            }

            switch (item.Kind)
            {
                case SettingsMenuItemKind.Resume:
                    return Close() ? new SettingsMenuDecision(SettingsMenuAction.Resumed, item) : SettingsMenuDecision.None;
                case SettingsMenuItemKind.Open:
                    return OpenPage(item.Page) ? new SettingsMenuDecision(SettingsMenuAction.OpenedPage, item) : SettingsMenuDecision.None;
                case SettingsMenuItemKind.Mute:
                case SettingsMenuItemKind.Toggle:
                    return SetSwitch(item, !IsOn(item)) ? new SettingsMenuDecision(SettingsMenuAction.Toggled, item) : SettingsMenuDecision.None;
                case SettingsMenuItemKind.Binding:
                    return StartRebind(item) ? new SettingsMenuDecision(SettingsMenuAction.AwaitingBinding, item) : SettingsMenuDecision.None;
                case SettingsMenuItemKind.Reset:
                    ResetPage();
                    return new SettingsMenuDecision(SettingsMenuAction.Reset, item);
                case SettingsMenuItemKind.Back:
                    return Back() ? new SettingsMenuDecision(SettingsMenuAction.WentBack, item) : SettingsMenuDecision.None;
                case SettingsMenuItemKind.Command:
                    return new SettingsMenuDecision(SettingsMenuAction.Command, item);
                default:
                    return SettingsMenuDecision.None;
            }
        }

        // 設定をまるごと既定にしないのは、ほかのページの値やゲームに固有の値 (地域・同意など) まで消さないため。
        public bool ResetPage()
        {
            if (!IsOpen || IsAwaitingBinding)
            {
                return false;
            }

            var changed = false;
            var bindingsReset = false;
            foreach (var item in _items.ToArray())
            {
                switch (item.Kind)
                {
                    case SettingsMenuItemKind.Volume:
                        changed |= SetValue(item, VolumeDefaults.VolumePercent(item.Channel));
                        break;
                    case SettingsMenuItemKind.Mute:
                        changed |= SetSwitch(item, VolumeDefaults.IsMuted(item.Channel));
                        break;
                    case SettingsMenuItemKind.Control:
                        changed |= SetValue(item, RangeOf(item).Clamp(ControlDefaults.Get(item.Control)));
                        break;
                    case SettingsMenuItemKind.Accessibility:
                        changed |= SetValue(item, ControlDefaults.Accessibility.Get(item.AccessibilityValue));
                        break;
                    case SettingsMenuItemKind.Toggle:
                        changed |= SetSwitch(item, ToggleOf(ControlDefaults, item.ToggleValue));
                        break;
                    case SettingsMenuItemKind.Binding:
                        if (_bindings != null && !bindingsReset)
                        {
                            _bindings.ResetAll();
                            bindingsReset = true;
                            _unsaved |= SettingsMenuSaveParts.Bindings;
                        }

                        if (bindingsReset)
                        {
                            changed = true;
                            ValueChanged?.Invoke(item);
                        }

                        break;
                }
            }

            return changed;
        }

        public bool CancelRebind()
        {
            if (_awaiting == null)
            {
                return false;
            }

            _bindings?.CancelRebind();

            // 取り消しを知らせない実装でも、メニューが入力待ちのまま動かなくならないようにする。
            _awaiting = null;
            return true;
        }

        public int ValueOf(SettingsMenuItem item)
        {
            switch (Check(item).Kind)
            {
                case SettingsMenuItemKind.Volume:
                    return Volume.VolumePercent(item.Channel);
                case SettingsMenuItemKind.Control:
                    return Controls.Get(item.Control);
                case SettingsMenuItemKind.Accessibility:
                    return Controls.Accessibility.Get(item.AccessibilityValue);
                default:
                    throw new ArgumentException("item '" + item.Id + "' (" + item.Kind + ") has no value to step", nameof(item));
            }
        }

        public ControlValueRange RangeOf(SettingsMenuItem item)
        {
            switch (Check(item).Kind)
            {
                case SettingsMenuItemKind.Volume:
                    return VolumeSettings.VolumeRange;
                case SettingsMenuItemKind.Control:
                    return Controls.Range(item.Control);
                case SettingsMenuItemKind.Accessibility:
                    return AccessibilitySettings.RangeOf(item.AccessibilityValue);
                default:
                    throw new ArgumentException("item '" + item.Id + "' (" + item.Kind + ") has no range", nameof(item));
            }
        }

        public bool IsOn(SettingsMenuItem item)
        {
            switch (Check(item).Kind)
            {
                case SettingsMenuItemKind.Mute:
                    return Volume.IsMuted(item.Channel);
                case SettingsMenuItemKind.Toggle:
                    return ToggleOf(Controls, item.ToggleValue);
                default:
                    throw new ArgumentException("item '" + item.Id + "' (" + item.Kind + ") is not an on/off item", nameof(item));
            }
        }

        public IReadOnlyList<BindingConflict> ConflictsOf(RebindSlot slot)
        {
            return _bindings?.FindConflicts(slot) ?? _noConflicts;
        }

        private static bool ToggleOf(ControlSettings settings, SettingsMenuToggle toggle)
        {
            switch (toggle)
            {
                case SettingsMenuToggle.InvertLookY:
                    return settings.InvertLookY;
                case SettingsMenuToggle.Rumble:
                    return settings.RumbleEnabled;
                case SettingsMenuToggle.ShowSubtitles:
                    return settings.ShowSubtitles;
                case SettingsMenuToggle.ReduceMotion:
                    return settings.Accessibility.ReduceMotion;
                default:
                    throw new ArgumentOutOfRangeException(nameof(toggle), toggle, "unknown settings menu toggle");
            }
        }

        private static ControlSettings WithToggle(ControlSettings settings, SettingsMenuToggle toggle, bool on)
        {
            switch (toggle)
            {
                case SettingsMenuToggle.InvertLookY:
                    return settings.WithInvertLookY(on);
                case SettingsMenuToggle.Rumble:
                    return settings.WithRumbleEnabled(on);
                case SettingsMenuToggle.ShowSubtitles:
                    return settings.WithShowSubtitles(on);
                case SettingsMenuToggle.ReduceMotion:
                    return settings.WithAccessibility(settings.Accessibility.WithReduceMotion(on));
                default:
                    throw new ArgumentOutOfRangeException(nameof(toggle), toggle, "unknown settings menu toggle");
            }
        }

        private static SettingsMenuItem Check(SettingsMenuItem item)
        {
            return item ?? throw new ArgumentNullException(nameof(item));
        }

        private bool SetValue(SettingsMenuItem item, int amount)
        {
            if (ValueOf(item) == amount)
            {
                return false;
            }

            switch (item.Kind)
            {
                case SettingsMenuItemKind.Volume:
                    Volume = Volume.WithVolume(item.Channel, amount);
                    break;
                case SettingsMenuItemKind.Control:
                    Controls = Controls.With(item.Control, amount);
                    break;
                case SettingsMenuItemKind.Accessibility:
                    Controls = Controls.WithAccessibility(Controls.Accessibility.With(item.AccessibilityValue, amount));
                    break;
            }

            Changed(item);
            return true;
        }

        private bool SetSwitch(SettingsMenuItem item, bool on)
        {
            if (IsOn(item) == on)
            {
                return false;
            }

            if (item.Kind == SettingsMenuItemKind.Mute)
            {
                Volume = Volume.WithMuted(item.Channel, on);
            }
            else
            {
                Controls = WithToggle(Controls, item.ToggleValue, on);
            }

            Changed(item);
            return true;
        }

        private void Changed(SettingsMenuItem item)
        {
            _unsaved |= PartOf(item.Kind);
            ValueChanged?.Invoke(item);
        }

        private bool StartRebind(SettingsMenuItem item)
        {
            if (_bindings == null)
            {
                return false;
            }

            // 待ち終えた知らせが StartRebind の中から来ても受け取れるよう、呼ぶ前に入力待ちにする。
            _awaiting = item;
            bool started;
            try
            {
                started = _bindings.StartRebind(item.Slot, result => FinishRebind(item, result));
            }
            catch
            {
                _awaiting = null;
                throw;
            }

            if (!started && ReferenceEquals(_awaiting, item))
            {
                _awaiting = null;
            }

            return started;
        }

        private void FinishRebind(SettingsMenuItem item, RebindResult result)
        {
            // 取り消した後や別の項目を待ち始めた後に届いた古い知らせは、今の入力待ちを終わらせない。
            if (!ReferenceEquals(_awaiting, item) || result == null)
            {
                return;
            }

            _awaiting = null;
            LastRebind = result;
            if (result.Changed)
            {
                Changed(item);
            }
        }

        private void Enter()
        {
            _items.Clear();
            foreach (var item in Spec.PageOf(Top.Page).Items)
            {
                if (item.Kind != SettingsMenuItemKind.Bindings)
                {
                    _items.Add(item);
                    continue;
                }

                if (_bindings == null)
                {
                    continue;
                }

                foreach (var slot in _bindings.RebindSlots)
                {
                    _items.Add(item.BindingFor(slot));
                }
            }

            if (Top.Focus < 0 || Top.Focus >= _items.Count)
            {
                Top.Focus = _items.Count > 0 ? 0 : MenuFocus.None;
            }
        }

        private void Flush()
        {
            if (_unsaved == SettingsMenuSaveParts.None)
            {
                return;
            }

            var parts = _unsaved;
            _unsaved = SettingsMenuSaveParts.None;
            SaveRequested?.Invoke(parts);
        }

        private sealed class Frame
        {
            public Frame(SettingsMenuPage page)
            {
                Page = page;
                Focus = MenuFocus.None;
            }

            public SettingsMenuPage Page { get; }

            public int Focus { get; set; }
        }
    }
}

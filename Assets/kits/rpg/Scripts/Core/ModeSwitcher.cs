using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 差し込んでいないモードへも切り替えられるようにし、まだ中身の無いモードがあっても進行を進められるようにする。
    public sealed class ModeSwitcher
    {
        private readonly Dictionary<ModeKind, IMode> _modes = new Dictionary<ModeKind, IMode>();
        private readonly Game _game;
        private bool _switching;

        internal ModeSwitcher(Game game)
        {
            _game = game;
        }

        public event Action<ModeKind, ModeKind> Changed;

        public ModeKind Current { get; private set; } = ModeKind.Field;

        // 戦闘からメニューを開かせないのは、戦闘の中の指示は戦闘のモードが受け持ち、戦闘の途中で装備や所持品を変えられないようにするため。
        public static bool CanSwitch(ModeKind from, ModeKind to)
        {
            return from == ModeKind.Field ? to != ModeKind.Field : to == ModeKind.Field;
        }

        public IMode Find(ModeKind kind)
        {
            return _modes.TryGetValue(kind, out var mode) ? mode : null;
        }

        // 今のモードを差し替えたときは、古いほうを出て新しいほうに入り直し、どちらも開いたままにならないようにする。
        public void Register(IMode mode)
        {
            if (mode == null)
            {
                throw new ArgumentNullException(nameof(mode));
            }

            var kind = SpecGuard.Defined(mode.Kind, nameof(mode));
            var old = Find(kind);
            if (ReferenceEquals(old, mode))
            {
                return;
            }

            RunGuarded(() =>
            {
                var active = kind == Current;
                if (active)
                {
                    old?.Leave(_game);
                }

                _modes[kind] = mode;
                if (active)
                {
                    mode.Enter(_game);
                }
            });
        }

        public bool Unregister(ModeKind kind)
        {
            var old = Find(kind);
            if (old == null)
            {
                return false;
            }

            RunGuarded(() =>
            {
                _modes.Remove(kind);
                if (kind == Current)
                {
                    old.Leave(_game);
                }
            });
            return true;
        }

        public void Tick(float deltaSeconds)
        {
            if (_switching)
            {
                return;
            }

            Find(Current)?.Tick(_game, deltaSeconds);
        }

        internal ModeSwitchResult Switch(ModeKind to, Action afterExit = null, Action beforeEnter = null)
        {
            SpecGuard.Defined(to, nameof(to));
            if (_switching)
            {
                return ModeSwitchResult.Busy;
            }

            if (to == Current)
            {
                return ModeSwitchResult.AlreadyThere;
            }

            if (!CanSwitch(Current, to))
            {
                return ModeSwitchResult.NotAllowed;
            }

            Move(to, afterExit, beforeEnter);
            return ModeSwitchResult.Switched;
        }

        // 読み込みは戦闘やメニューの途中でも起こるので、決まった道筋を通らずにフィールドへ戻す。
        internal void ResetToField(Action afterExit, Action beforeEnter)
        {
            if (_switching)
            {
                throw new InvalidOperationException("the game cannot be restored while a mode is being entered or left");
            }

            if (Current == ModeKind.Field)
            {
                afterExit?.Invoke();
                beforeEnter?.Invoke();
                return;
            }

            Move(ModeKind.Field, afterExit, beforeEnter);
        }

        private void Move(ModeKind to, Action afterExit, Action beforeEnter)
        {
            var from = Current;
            RunGuarded(() =>
            {
                Find(from)?.Leave(_game);
                afterExit?.Invoke();
                beforeEnter?.Invoke();
                Current = to;
                Find(to)?.Enter(_game);
            });
            Changed?.Invoke(from, to);
        }

        // 入る・出るの途中でまた切り替えると、出きっていないモードに入り直すことになるので、その間の切り替えは Busy で断る。
        private void RunGuarded(Action action)
        {
            if (_switching)
            {
                throw new InvalidOperationException("modes cannot be registered or removed while a mode is being entered or left");
            }

            _switching = true;
            try
            {
                action();
            }
            finally
            {
                _switching = false;
            }
        }
    }
}

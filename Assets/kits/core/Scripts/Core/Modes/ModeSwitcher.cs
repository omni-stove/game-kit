using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 差し込んでいない場面へも切り替えられるようにし、まだ中身の無い場面があっても進行を進められるようにする。
    public sealed class ModeSwitcher<TKind, TContext> : IModeRegistry<TKind, TContext>
        where TKind : struct, Enum
    {
        private readonly Dictionary<TKind, IMode<TKind, TContext>> _modes = new Dictionary<TKind, IMode<TKind, TContext>>();
        private readonly TContext _context;
        private readonly Func<TKind, TKind, bool> _canSwitch;
        private bool _switching;

        public ModeSwitcher(TContext context, TKind start, Func<TKind, TKind, bool> canSwitch = null)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            _context = context;
            Current = SpecGuard.Defined(start, nameof(start));
            _canSwitch = canSwitch;
        }

        public event Action<TKind, TKind> Changed;

        public TKind Current { get; private set; }

        public IMode<TKind, TContext> Find(TKind kind)
        {
            return _modes.TryGetValue(kind, out var mode) ? mode : null;
        }

        // 今の場面を差し替えたときは、古いほうを出て新しいほうに入り直し、どちらも開いたままにならないようにする。
        public void Register(IMode<TKind, TContext> mode)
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
                var active = IsCurrent(kind);
                if (active)
                {
                    old?.Leave(_context);
                }

                _modes[kind] = mode;
                if (active)
                {
                    mode.Enter(_context);
                }
            });
        }

        public bool Unregister(TKind kind)
        {
            var old = Find(kind);
            if (old == null)
            {
                return false;
            }

            RunGuarded(() =>
            {
                _modes.Remove(kind);
                if (IsCurrent(kind))
                {
                    old.Leave(_context);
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

            Find(Current)?.Tick(_context, deltaSeconds);
        }

        // 切り替えの前後でそろえる状態を呼ぶ側が先に変えると、出る場面が変わった後の状態を見てしまうので、出た後と入る前に呼ぶ口を受ける。
        public ModeSwitchOutcome Switch(TKind to, Action afterExit = null, Action beforeEnter = null)
        {
            SpecGuard.Defined(to, nameof(to));
            if (_switching)
            {
                return ModeSwitchOutcome.Busy;
            }

            if (IsCurrent(to))
            {
                return ModeSwitchOutcome.AlreadyThere;
            }

            if (_canSwitch != null && !_canSwitch(Current, to))
            {
                return ModeSwitchOutcome.NotAllowed;
            }

            Move(to, afterExit, beforeEnter);
            return ModeSwitchOutcome.Switched;
        }

        // 読み込みのようにどの場面の途中でも起こる入れ替えのために、切り替えの決まりを通らずに移す。もう居るなら出入りはせず、状態だけをそろえる。
        public void Reset(TKind to, Action afterExit = null, Action beforeEnter = null)
        {
            SpecGuard.Defined(to, nameof(to));
            if (_switching)
            {
                throw new InvalidOperationException("the mode cannot be reset while a mode is being entered or left");
            }

            if (IsCurrent(to))
            {
                afterExit?.Invoke();
                beforeEnter?.Invoke();
                return;
            }

            Move(to, afterExit, beforeEnter);
        }

        private bool IsCurrent(TKind kind)
        {
            return EqualityComparer<TKind>.Default.Equals(kind, Current);
        }

        private void Move(TKind to, Action afterExit, Action beforeEnter)
        {
            var from = Current;
            RunGuarded(() =>
            {
                Find(from)?.Leave(_context);
                afterExit?.Invoke();
                beforeEnter?.Invoke();
                Current = to;
                Find(to)?.Enter(_context);
            });
            Changed?.Invoke(from, to);
        }

        // 入る・出るの途中でまた切り替えると、出きっていない場面に入り直すことになるので、その間の切り替えは Busy で断り、差し込みは例外にする。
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

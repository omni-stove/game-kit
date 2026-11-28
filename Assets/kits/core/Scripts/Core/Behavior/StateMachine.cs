using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class StateMachine<TState>
    {
        private readonly Dictionary<TState, State> _states;
        private readonly List<Transition> _anyTransitions = new List<Transition>();
        private readonly IEqualityComparer<TState> _comparer;
        private State _current;
        private bool _changing;

        public StateMachine()
            : this(null)
        {
        }

        public StateMachine(IEqualityComparer<TState> comparer)
        {
            _comparer = comparer ?? EqualityComparer<TState>.Default;
            _states = new Dictionary<TState, State>(_comparer);
        }

        public bool IsStarted => _current != null;

        public TState Current
        {
            get
            {
                if (_current == null)
                {
                    throw new InvalidOperationException("the state machine has not started");
                }

                return _current.Key;
            }
        }

        public bool HasPrevious { get; private set; }

        public TState Previous { get; private set; }

        public int TicksInState { get; private set; }

        public long TickCount { get; private set; }

        public IEnumerable<TState> States => _states.Keys;

        public bool Has(TState state)
        {
            return state != null && _states.ContainsKey(state);
        }

        public void AddState(TState state)
        {
            AddState(state, null, null, null);
        }

        // 扱い手は要らないものに null を渡す。入る・出るは状態が替わるときに 1 度、毎回は Tick ごとに呼ぶ。
        public void AddState(TState state, Action enter, Action tick, Action exit)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (_states.ContainsKey(state))
            {
                throw new ArgumentException("state '" + state + "' is already added", nameof(state));
            }

            _states.Add(state, new State(state, enter, tick, exit));
        }

        // 移る条件は足した順に見て、最初に満たしたものへ移る。
        public void AddTransition(TState from, TState to, Func<bool> when)
        {
            var source = Find(from, nameof(from));
            Find(to, nameof(to));
            source.Transitions.Add(new Transition(to, when ?? throw new ArgumentNullException(nameof(when))));
        }

        // どの状態からでも移る条件。その状態の条件より先に見る。移り先に今いるときは見ない (毎回入り直さないため)。
        public void AddAnyTransition(TState to, Func<bool> when)
        {
            Find(to, nameof(to));
            _anyTransitions.Add(new Transition(to, when ?? throw new ArgumentNullException(nameof(when))));
        }

        public void Start(TState state)
        {
            if (_current != null)
            {
                throw new InvalidOperationException("the state machine has already started in '" + _current.Key + "'");
            }

            var next = Find(state, nameof(state));
            Enter(next);
        }

        // 1 刻みで移るのは 1 度だけ。入った先の条件がすぐ満ちても次の刻みまで待たせ、条件の輪で止まらなくなるのを防ぐ。
        public bool Tick()
        {
            if (_current == null)
            {
                throw new InvalidOperationException("start the state machine before ticking it");
            }

            Guard();
            State next;
            _changing = true;
            try
            {
                next = NextState();
            }
            finally
            {
                _changing = false;
            }

            if (next != null)
            {
                Switch(next);
            }

            _changing = true;
            try
            {
                _current.Tick?.Invoke();
            }
            finally
            {
                _changing = false;
            }

            TicksInState++;
            TickCount++;
            return next != null;
        }

        public void ChangeTo(TState state)
        {
            if (_current == null)
            {
                throw new InvalidOperationException("start the state machine before changing its state");
            }

            Guard();
            Switch(Find(state, nameof(state)));
        }

        public void Stop()
        {
            if (_current == null)
            {
                return;
            }

            Guard();
            var leaving = _current;
            _changing = true;
            try
            {
                leaving.Exit?.Invoke();
            }
            finally
            {
                _changing = false;
            }

            Previous = leaving.Key;
            HasPrevious = true;
            _current = null;
            TicksInState = 0;
        }

        private State NextState()
        {
            foreach (var transition in _anyTransitions)
            {
                if (!_comparer.Equals(transition.To, _current.Key) && transition.When())
                {
                    return _states[transition.To];
                }
            }

            foreach (var transition in _current.Transitions)
            {
                if (transition.When())
                {
                    return _states[transition.To];
                }
            }

            return null;
        }

        private void Switch(State next)
        {
            var leaving = _current;
            _changing = true;
            try
            {
                leaving.Exit?.Invoke();
            }
            finally
            {
                _changing = false;
            }

            Previous = leaving.Key;
            HasPrevious = true;
            Enter(next);
        }

        private void Enter(State next)
        {
            _current = next;
            TicksInState = 0;
            _changing = true;
            try
            {
                next.Enter?.Invoke();
            }
            finally
            {
                _changing = false;
            }
        }

        // 扱い手の中から状態を替えると、出る・入るの順が崩れて出ていない状態に入り直すので断る。替えたいときは移る条件で書く。
        private void Guard()
        {
            if (_changing)
            {
                throw new InvalidOperationException("the state cannot change from inside an enter, tick or exit handler or a transition condition; add a transition instead");
            }
        }

        private State Find(TState state, string paramName)
        {
            if (state == null)
            {
                throw new ArgumentNullException(paramName);
            }

            if (!_states.TryGetValue(state, out var found))
            {
                throw new ArgumentException("state '" + state + "' is not added", paramName);
            }

            return found;
        }

        private sealed class State
        {
            public State(TState key, Action enter, Action tick, Action exit)
            {
                Key = key;
                Enter = enter;
                Tick = tick;
                Exit = exit;
            }

            public TState Key { get; }

            public Action Enter { get; }

            public Action Tick { get; }

            public Action Exit { get; }

            public List<Transition> Transitions { get; } = new List<Transition>();
        }

        private readonly struct Transition
        {
            public Transition(TState to, Func<bool> when)
            {
                To = to;
                When = when;
            }

            public TState To { get; }

            public Func<bool> When { get; }
        }
    }
}

using System;

namespace GameKit.Core
{
    public sealed class PredictionBuffer<TInput, TState>
    {
        // 60Hz で約 2 秒分を持てる大きさにしてある。
        public const int DefaultCapacity = 128;

        // 巻き戻して同じ入力を流し直すので、simulate は同じ引数なら同じ結果を返すものを渡す。
        private readonly Func<TState, TInput, TState> _simulate;
        private readonly Func<TState, TState, float> _measureError;
        private readonly TickHistory<Step> _history;

        public float Tolerance { get; }

        public int Capacity => _history.Capacity;

        public int Count => _history.Count;

        public int CurrentTick { get; private set; }

        public TState Current { get; private set; }

        public int LastConfirmedTick { get; private set; }

        public PredictionBuffer(
            Func<TState, TInput, TState> simulate,
            Func<TState, TState, float> measureError,
            float tolerance,
            int capacity = DefaultCapacity)
        {
            _simulate = simulate ?? throw new ArgumentNullException(nameof(simulate));
            _measureError = measureError ?? throw new ArgumentNullException(nameof(measureError));

            if (!(tolerance >= 0f) || float.IsInfinity(tolerance))
            {
                throw new ArgumentOutOfRangeException(nameof(tolerance), tolerance, "tolerance must be finite and not negative");
            }

            Tolerance = tolerance;
            _history = new TickHistory<Step>(capacity, SameTickRule.Overwrite);
        }

        public void Reset(int tick, TState state)
        {
            _history.Clear();
            CurrentTick = tick;
            LastConfirmedTick = tick;
            Current = state;
        }

        public TState Predict(int tick, TInput input)
        {
            if (tick <= CurrentTick)
            {
                throw new ArgumentOutOfRangeException(nameof(tick), tick, "tick must be newer than CurrentTick");
            }

            var state = _simulate(Current, input);
            _history.Record(tick, new Step(input, state));
            CurrentTick = tick;
            Current = state;
            return state;
        }

        public bool TryGet(int tick, out TInput input, out TState state)
        {
            if (!_history.TryFind(tick, out var index))
            {
                input = default;
                state = default;
                return false;
            }

            var step = _history.ValueAt(index);
            input = step.Input;
            state = step.State;
            return true;
        }

        public ReconcileResult Reconcile(int tick, TState authoritative)
        {
            if (tick <= LastConfirmedTick || !_history.TryFind(tick, out var index))
            {
                return new ReconcileResult(ReconcileOutcome.Ignored, tick, 0f, 0);
            }

            var error = _measureError(_history.ValueAt(index).State, authoritative);
            if (float.IsNaN(error) || error < 0f)
            {
                throw new InvalidOperationException("measureError must return zero or a positive value");
            }

            // tick までの記録はもう巻き戻しに使わない
            _history.DropOldest(index + 1);
            LastConfirmedTick = tick;

            if (error <= Tolerance)
            {
                return new ReconcileResult(ReconcileOutcome.Matched, tick, error, 0);
            }

            var state = authoritative;
            for (var i = 0; i < _history.Count; i++)
            {
                var input = _history.ValueAt(i).Input;
                state = _simulate(state, input);
                _history.ReplaceAt(i, new Step(input, state));
            }

            Current = state;
            return new ReconcileResult(ReconcileOutcome.Corrected, tick, error, _history.Count);
        }

        private readonly struct Step
        {
            public Step(TInput input, TState state)
            {
                Input = input;
                State = state;
            }

            public TInput Input { get; }

            public TState State { get; }
        }
    }
}

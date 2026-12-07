using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 同じ知らせを複数の持ち主が受けるとき、それぞれが走らせると同じ処理が重なるので、1 本を待ち合わせる。
    public sealed class SingleFlight<T>
    {
        private readonly List<Waiter> _waiters = new List<Waiter>();
        private Action _cancel;
        private int _flight;
        private bool _running;

        public bool Running => _running;

        public Waiter Join(Func<Action<T, string>, Action> start, Action<T, string> done)
        {
            if (start == null)
            {
                throw new ArgumentNullException(nameof(start));
            }

            if (done == null)
            {
                throw new ArgumentNullException(nameof(done));
            }

            var waiter = new Waiter(this, done);
            _waiters.Add(waiter);
            if (_running)
            {
                return waiter;
            }

            _running = true;
            var flight = ++_flight;
            var cancel = start((result, error) => Finish(flight, result, error));
            // start の中で終わっていたら、もう取り消すものは無い
            if (_running && flight == _flight)
            {
                _cancel = cancel;
            }

            return waiter;
        }

        public void Cancel()
        {
            var waiters = _waiters.ToArray();
            _waiters.Clear();
            if (_running)
            {
                _running = false;
                _flight++;
                var cancel = _cancel;
                _cancel = null;
                cancel?.Invoke();
            }

            // 返事を捨てると、取り消していない側の持ち主が待ち続けたままになる
            foreach (var waiter in waiters)
            {
                waiter.Done(default, "cancelled");
            }
        }

        private void Finish(int flight, T result, string error)
        {
            if (!_running || flight != _flight)
            {
                return;
            }

            _running = false;
            _cancel = null;
            var waiters = _waiters.ToArray();
            _waiters.Clear();
            foreach (var waiter in waiters)
            {
                waiter.Done(result, error);
            }
        }

        public sealed class Waiter
        {
            private readonly SingleFlight<T> _owner;
            private readonly Action<T, string> _done;

            internal Waiter(SingleFlight<T> owner, Action<T, string> done)
            {
                _owner = owner;
                _done = done;
            }

            // 他の待つ人がいるかもしれないので、走っているものは止めない。
            public void Leave()
            {
                _owner._waiters.Remove(this);
            }

            internal void Done(T result, string error)
            {
                _done(result, error);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using Rpg.Core;

namespace Rpg.Runtime
{
    // 1 ラウンド分の出来事の列を、1 つずつ決まった秒だけ見せる。戦闘は 1 ラウンドをまとめて進めるので、見せる側が後から順に流す。
    // ラウンドとターンの始まりは見せる物が無いので、秒をかけずに通り過ぎる。
    public sealed class BattlePlayback
    {
        private readonly Queue<BattleEvent> _queue = new Queue<BattleEvent>();
        private float _stepSeconds;
        private float _left;

        public BattlePlayback(float stepSeconds)
        {
            StepSeconds = stepSeconds;
        }

        public float StepSeconds
        {
            get => _stepSeconds;
            set
            {
                if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), value, "the step must be finite and not negative");
                }

                _stepSeconds = value;
            }
        }

        // 今見せている出来事。見せていなければ null
        public BattleEvent Current { get; private set; }

        public bool IsPlaying => Current != null || _queue.Count > 0;

        public int Pending => _queue.Count;

        public static bool IsShown(BattleEventKind kind)
        {
            return kind != BattleEventKind.RoundStarted && kind != BattleEventKind.TurnStarted;
        }

        public void Enqueue(IEnumerable<BattleEvent> events)
        {
            if (events == null)
            {
                throw new ArgumentNullException(nameof(events));
            }

            foreach (var happened in events)
            {
                if (happened != null && IsShown(happened.Kind))
                {
                    _queue.Enqueue(happened);
                }
            }
        }

        // 経った秒だけ進め、この間に見せ始めた出来事を started に足す。秒が 0 の出来事は同じ呼び出しのうちに次へ送る。
        public void Advance(float deltaSeconds, ICollection<BattleEvent> started)
        {
            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            if (Current == null && !StartNext(started))
            {
                return;
            }

            _left -= deltaSeconds;
            while (_left <= 0f)
            {
                var carried = -_left;
                Current = null;
                if (!StartNext(started))
                {
                    return;
                }

                _left -= carried;
            }
        }

        // 今の出来事を見終えたことにして、次の出来事を見せ始める。
        public void Skip(ICollection<BattleEvent> started)
        {
            if (Current == null)
            {
                StartNext(started);
                return;
            }

            Current = null;
            StartNext(started);
        }

        public void Clear()
        {
            _queue.Clear();
            Current = null;
            _left = 0f;
        }

        private bool StartNext(ICollection<BattleEvent> started)
        {
            if (_queue.Count == 0)
            {
                return false;
            }

            Current = _queue.Dequeue();
            _left = _stepSeconds;
            started?.Add(Current);
            return true;
        }
    }
}

using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 時刻は呼ぶ側が渡す。戻る時刻を渡されても、過ぎた時間を取り消さず、止まっていたものとして扱う。
    public sealed class MusicDuckModel
    {
        // 秒数を決めずに頼まれた理由の終わり。取り下げられるまで続く。
        private const double _held = double.PositiveInfinity;

        private readonly Dictionary<string, double> _ends = new Dictionary<string, double>(StringComparer.Ordinal);
        private readonly List<string> _expired = new List<string>();
        private bool _started;
        private double _now;
        private double _lastEnd = double.NegativeInfinity;
        private float _level = 1f;

        public MusicDuckModel(MusicDuckSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public MusicDuckSpec Spec { get; }

        // 最後に渡された時刻での倍率。
        public float Level => _level;

        public int ReasonCount => _ends.Count;

        public bool IsDucking(string reason)
        {
            return _ends.ContainsKey(SpecGuard.RequiredReferenceId(reason, nameof(reason)));
        }

        // 取り下げるまで下げる。同じ理由を秒数つきで頼んでいたら、取り下げるまで続くほうに替える。
        public void Duck(string reason, double now)
        {
            var key = SpecGuard.RequiredReferenceId(reason, nameof(reason));
            Advance(now);
            _ends[key] = _held;
        }

        // seconds たてば自分から終わる。同じ理由がもう頼まれていたら、長く続くほうを残す。
        public void Duck(string reason, double seconds, double now)
        {
            var key = SpecGuard.RequiredReferenceId(reason, nameof(reason));
            if (!(seconds >= 0.0) || double.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, nameof(seconds) + " must be a finite number not less than 0");
            }

            Advance(now);
            var end = _now + seconds;
            if (_ends.TryGetValue(key, out var current) && current >= end)
            {
                return;
            }

            _ends[key] = end;
        }

        // 頼まれていない理由なら何もせず false を返す。
        public bool Release(string reason, double now)
        {
            var key = SpecGuard.RequiredReferenceId(reason, nameof(reason));
            Advance(now);
            if (!_ends.Remove(key))
            {
                return false;
            }

            _lastEnd = Math.Max(_lastEnd, _now);
            return true;
        }

        public float LevelAt(double now)
        {
            Advance(now);
            return _level;
        }

        private void Advance(double now)
        {
            SpecGuard.Finite(now, nameof(now));
            if (!_started)
            {
                _started = true;
                _now = now;
                return;
            }

            if (now <= _now)
            {
                return;
            }

            // 間に理由が終わっても、その時刻から戻し始めるよう、下げたままにする区間と戻す区間に分けて進める。
            var holdUntil = HoldUntil();
            var t = _now;
            if (holdUntil > t)
            {
                var downTo = Math.Min(now, holdUntil);
                _level = Toward(_level, Spec.DuckedLevel, downTo - t, Spec.DuckSeconds);
                t = downTo;
            }

            if (now > t)
            {
                _level = Toward(_level, 1f, now - t, Spec.RestoreSeconds);
            }

            _now = now;
            DropEnded();
        }

        private double HoldUntil()
        {
            var last = _lastEnd;
            foreach (var end in _ends.Values)
            {
                last = Math.Max(last, end);
            }

            return last + Spec.RestoreDelaySeconds;
        }

        private void DropEnded()
        {
            _expired.Clear();
            foreach (var pair in _ends)
            {
                if (pair.Value <= _now)
                {
                    _expired.Add(pair.Key);
                }
            }

            foreach (var key in _expired)
            {
                _lastEnd = Math.Max(_lastEnd, _ends[key]);
                _ends.Remove(key);
            }
        }

        // 下げる幅の全体を seconds で動く速さで、今の倍率から寄せる。途中で向きが変わっても倍率が飛ばない。
        private float Toward(float level, float target, double elapsed, float seconds)
        {
            var span = 1f - Spec.DuckedLevel;
            if (seconds <= 0f || span <= 0f)
            {
                return target;
            }

            var step = (float)(span * elapsed / seconds);
            return level < target ? Math.Min(target, level + step) : Math.Max(target, level - step);
        }
    }
}

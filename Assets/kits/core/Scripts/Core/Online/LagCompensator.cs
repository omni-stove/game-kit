using System;
using System.Collections.Generic;
using System.Numerics;

namespace GameKit.Core
{
    // 姿勢 (しゃがみ・伏せ・盾など) の種類と補間のしかたはゲームごとに違うので、姿勢の値の型と履歴の作り方を呼ぶ側から受け取る。
    public sealed class LagCompensator<TStance>
    {
        // 60Hz で約 200ms までにしてある。
        public const int DefaultMaxRewindTicks = 12;

        private readonly Dictionary<int, HitboxHistory> _histories = new Dictionary<int, HitboxHistory>();
        private readonly Dictionary<int, IStanceHistory<TStance>> _stances = new Dictionary<int, IStanceHistory<TStance>>();
        private readonly Func<int, IStanceHistory<TStance>> _createStanceHistory;

        public int HistoryCapacity { get; }

        public int MaxRewindTicks { get; }

        public LagCompensator(
            Func<int, IStanceHistory<TStance>> createStanceHistory,
            int historyCapacity = HitboxHistory.DefaultCapacity,
            int maxRewindTicks = DefaultMaxRewindTicks)
        {
            if (historyCapacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(historyCapacity), historyCapacity, "historyCapacity must be positive");
            }

            if (maxRewindTicks < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRewindTicks), maxRewindTicks, "maxRewindTicks must not be negative");
            }

            _createStanceHistory = createStanceHistory ?? throw new ArgumentNullException(nameof(createStanceHistory));
            HistoryCapacity = historyCapacity;
            MaxRewindTicks = maxRewindTicks;
        }

        public void Record(int tick, int entityId, Vector3 position)
        {
            RecordPosition(tick, entityId, position, Vector3.Zero);
        }

        public void Record(int tick, int entityId, Vector3 position, TStance stance)
        {
            Record(tick, entityId, position, stance, Vector3.Zero);
        }

        public void Record(int tick, int entityId, Vector3 position, TStance stance, Vector3 lean)
        {
            // 位置の履歴が古い tick を拒んだときに姿勢だけ記録されないよう、位置を先に記録する
            RecordPosition(tick, entityId, position, lean);

            if (!_stances.TryGetValue(entityId, out var history))
            {
                history = _createStanceHistory(HistoryCapacity)
                    ?? throw new InvalidOperationException("the stance history factory returned null");
                _stances.Add(entityId, history);
            }

            history.Record(tick, stance);
        }

        public bool Remove(int entityId)
        {
            var removedStance = _stances.Remove(entityId);
            return _histories.Remove(entityId) || removedStance;
        }

        public IReadOnlyDictionary<int, Vector3> Rewind(double tick)
        {
            var result = new Dictionary<int, Vector3>();
            foreach (var pair in _histories)
            {
                if (pair.Value.TrySample(tick, out var position))
                {
                    result.Add(pair.Key, position);
                }
            }

            return result;
        }

        public IReadOnlyDictionary<int, Vector3> Rewind(double tick, int currentTick)
        {
            return Rewind(ClampTick(tick, currentTick));
        }

        // 巻き戻し幅の上限はかけないので、呼ぶ側は ClampTick で丸めた tick を渡す。
        public IReadOnlyDictionary<int, TStance> RewindStance(double tick)
        {
            var result = new Dictionary<int, TStance>();
            foreach (var pair in _stances)
            {
                if (pair.Value.TrySample(tick, out var stance))
                {
                    result.Add(pair.Key, stance);
                }
            }

            return result;
        }

        public IReadOnlyDictionary<int, Vector3> RewindLean(double tick)
        {
            var result = new Dictionary<int, Vector3>();
            foreach (var pair in _histories)
            {
                if (pair.Value.TrySample(tick, out _, out var lean))
                {
                    result.Add(pair.Key, lean);
                }
            }

            return result;
        }

        public double ClampTick(double tick, int currentTick)
        {
            if (double.IsNaN(tick))
            {
                return tick;
            }

            // float で受け渡すと長く動かしたサーバーの tick (2^23 以上) で小数部が消え、tick の間の補間が効かなくなる。
            var oldest = (double)currentTick - MaxRewindTicks;
            return Math.Min(Math.Max(tick, oldest), currentTick);
        }

        private void RecordPosition(int tick, int entityId, Vector3 position, Vector3 lean)
        {
            if (!_histories.TryGetValue(entityId, out var history))
            {
                history = new HitboxHistory(HistoryCapacity);
                _histories.Add(entityId, history);
            }

            history.Record(tick, position, lean);
        }
    }
}

namespace GameKit.Core
{
    // 生成の入口を総称でない型に置くのは、総称型の static メンバーは呼ぶ側が型引数を毎回書くことになるため。
    public static class StanceHistory
    {
        public static LagCompensator<TStance> NewCompensator<TStance>(
            int historyCapacity = HitboxHistory.DefaultCapacity,
            int maxRewindTicks = LagCompensator<TStance>.DefaultMaxRewindTicks)
        {
            return new LagCompensator<TStance>(capacity => new StanceHistory<TStance>(capacity), historyCapacity, maxRewindTicks);
        }
    }

    // 位置 (HitboxHistory) と違って補間しない。姿勢はある tick で切り替わるもので、
    // 途中の姿勢 (半分しゃがんだカプセルなど) はサーバーにもクライアントにも存在しないため。
    public sealed class StanceHistory<TStance> : IStanceHistory<TStance>
    {
        private readonly TickHistory<TStance> _history;

        public StanceHistory(int capacity = HitboxHistory.DefaultCapacity)
        {
            _history = new TickHistory<TStance>(capacity, SameTickRule.Overwrite);
        }

        public int Capacity => _history.Capacity;

        public int Count => _history.Count;

        public void Record(int tick, TStance stance)
        {
            _history.Record(tick, stance);
        }

        public bool TrySample(double tick, out TStance stance)
        {
            return _history.TrySample(tick, out stance);
        }
    }
}

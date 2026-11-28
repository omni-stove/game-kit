namespace GameKit.Core
{
    public interface IStanceHistory<TStance>
    {
        void Record(int tick, TStance stance);

        bool TrySample(double tick, out TStance stance);
    }
}

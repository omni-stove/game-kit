using GameKit.Core;

namespace GameKit.Runtime
{
    public interface IAircraftConditionSource
    {
        AircraftCondition Condition { get; }
    }
}

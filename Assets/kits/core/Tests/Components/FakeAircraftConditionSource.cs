using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed class FakeAircraftConditionSource : MonoBehaviour, IAircraftConditionSource
    {
        public AircraftCondition Condition { get; set; } = AircraftCondition.Intact;
    }
}

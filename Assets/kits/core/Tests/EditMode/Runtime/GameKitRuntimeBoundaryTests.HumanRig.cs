using System;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] HumanRigTypes =
        {
            typeof(HandGrip),
            typeof(HumanArm),
            typeof(HumanArmSettings),
            typeof(BoneTurns),
            typeof(HumanTorso),
            typeof(HumanLook),
            typeof(HumanLookSettings),
            typeof(HandContact),
            typeof(HandContactSettings),
            typeof(FootContact),
            typeof(HumanRecoil),
            typeof(HumanRecoilSettings),
            typeof(HumanSway),
        };
    }
}

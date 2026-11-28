namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea BehaviorArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(Blackboard),
                typeof(BehaviorTree),
                typeof(BehaviorTreeJson),
                typeof(StateMachine<>),
            },
            new[]
            {
                typeof(Blackboard),
                typeof(BehaviorHandlers),
                typeof(BehaviorTree),
                typeof(BehaviorTreeJson),
                typeof(StateMachine<>),
            });
    }
}

using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] BehaviorTypes =
        {
            typeof(BehaviorArgs),
            typeof(BehaviorContext),
            typeof(BehaviorHandlers),
            typeof(BehaviorNodeKind),
            typeof(BehaviorNodeSpec),
            typeof(BehaviorParallelPolicy),
            typeof(BehaviorRandom),
            typeof(BehaviorStatus),
            typeof(BehaviorTree),
            typeof(BehaviorTreeJson),
            typeof(BehaviorTreeSpec),
            typeof(Blackboard),
            typeof(BlackboardValue),
            typeof(BlackboardValueKind),
            typeof(StateMachine<>),
        };
    }
}

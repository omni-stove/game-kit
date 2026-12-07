namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea TuningArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(ServerDataJson),
                typeof(SpecJsonReader),
                typeof(SpecGuard),
                typeof(SpecLists),
                typeof(MissingList),
                typeof(IdTable<>),
                typeof(ContentReferenceProblem),
                typeof(TuningJsonException),
            },
            new[]
            {
                typeof(ServerDataJson),
                typeof(SpecJsonReader),
                typeof(SpecGuard),
                typeof(SpecLists),
                typeof(MissingList),
                typeof(IdTable<>),
                typeof(ContentReferenceProblem),
            });
    }
}

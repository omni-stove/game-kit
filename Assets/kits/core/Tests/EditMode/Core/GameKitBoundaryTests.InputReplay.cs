namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea InputReplayArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(InputReplay),
                typeof(InputReplayHeader),
                typeof(InputReplayFile),
                typeof(InputReplayRecorder<>),
                typeof(InputReplayPlayer<>),
                typeof(InputReplayStore),
                typeof(InputReplayBytes),
                typeof(StateHash),
            },
            new[]
            {
                typeof(InputReplayFile),
                typeof(InputReplayRecorder<>),
                typeof(InputReplayPlayer<>),
                typeof(InputReplayStore),
                typeof(InputReplayBytes),
                typeof(StateHash),
            });
    }
}

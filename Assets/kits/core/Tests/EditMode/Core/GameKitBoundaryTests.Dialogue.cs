namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea DialogueArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(DialogueSpec),
                typeof(DialogueDefinition),
                typeof(DialogueNode),
                typeof(DialogueChoice),
                typeof(DialogueJson),
                typeof(DialogueRunner),
                typeof(DialogueRefusal),
            },
            new[]
            {
                typeof(DialogueSpec),
                typeof(DialogueDefinition),
                typeof(DialogueNode),
                typeof(DialogueChoice),
                typeof(DialogueJson),
                typeof(DialogueRunner),
                typeof(DialogueRefusal),
            });
    }
}

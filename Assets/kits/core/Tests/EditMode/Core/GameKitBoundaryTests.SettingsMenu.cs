namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea SettingsMenuArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(SettingsMenu),
                typeof(SettingsMenuAction),
                typeof(SettingsMenuDecision),
                typeof(SettingsMenuItem),
                typeof(SettingsMenuItemKind),
                typeof(SettingsMenuJson),
                typeof(SettingsMenuKeys),
                typeof(SettingsMenuLog),
                typeof(SettingsMenuPage),
                typeof(SettingsMenuPageSpec),
                typeof(SettingsMenuSaveParts),
                typeof(SettingsMenuSpec),
                typeof(SettingsMenuToggle),
                typeof(ISettingsMenuBindings),
            },
            new[]
            {
                typeof(SettingsMenu),
                typeof(SettingsMenuItem),
                typeof(SettingsMenuJson),
                typeof(SettingsMenuKeys),
                typeof(SettingsMenuSpec),
                typeof(ISettingsMenuBindings),
            });
    }
}

namespace GameKit.Core
{
    public readonly struct SettingsMenuDecision
    {
        public SettingsMenuDecision(SettingsMenuAction action, SettingsMenuItem item)
        {
            Action = action;
            Item = item;
        }

        public static SettingsMenuDecision None => default;

        public SettingsMenuAction Action { get; }

        public SettingsMenuItem Item { get; }
    }
}

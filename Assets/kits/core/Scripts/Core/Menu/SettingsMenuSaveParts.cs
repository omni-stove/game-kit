using System;

namespace GameKit.Core
{
    [Flags]
    public enum SettingsMenuSaveParts
    {
        None = 0,

        Volume = 1,

        Controls = 2,

        Bindings = 4,
    }
}

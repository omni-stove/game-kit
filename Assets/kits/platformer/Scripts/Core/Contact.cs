using System;

namespace Platformer.Core
{
    [Flags]
    public enum Contact
    {
        None = 0,
        Ground = 1,
        Ceiling = 2,
        WallLeft = 4,
        WallRight = 8,
        Spike = 16,
    }
}

using System;

namespace Action3D.Core
{
    // 動かしたときに当たった面。
    [Flags]
    public enum Contact
    {
        None = 0,
        Ground = 1 << 0,
        Ceiling = 1 << 1,
        Wall = 1 << 2,
    }
}

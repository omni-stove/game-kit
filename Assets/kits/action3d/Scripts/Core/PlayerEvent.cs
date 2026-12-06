using System;

namespace Action3D.Core
{
    // 1 刻みの間に起きたこと。音や揺れを出す側が、状態の差を自分で比べずに済むよう返す。
    [Flags]
    public enum PlayerEvent
    {
        None = 0,
        Jumped = 1 << 0,
        DoubleJumped = 1 << 1,
        WallJumped = 1 << 2,
        PoundStarted = 1 << 3,
        PoundLanded = 1 << 4,
        Landed = 1 << 5,
        CheckpointReached = 1 << 6,
        Respawned = 1 << 7,
    }
}

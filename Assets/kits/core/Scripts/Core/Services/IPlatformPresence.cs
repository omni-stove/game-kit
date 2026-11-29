using System;

namespace GameKit.Core
{
    public interface IPlatformPresence
    {
        event Action<PlatformPresence> Changed;

        PlatformPresence Current { get; }

        // 消すときは PlatformPresence.None を渡す。
        void Set(PlatformPresence presence);
    }
}

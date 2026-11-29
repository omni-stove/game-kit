using System;

namespace GameKit.Core
{
    public sealed class OfflinePlatformPresence : IPlatformPresence
    {
        public event Action<PlatformPresence> Changed;

        public PlatformPresence Current { get; private set; } = PlatformPresence.None;

        // 毎フレーム同じ状態を置く呼び方でも知らせが溢れないよう、変わったときだけ知らせる。
        public void Set(PlatformPresence presence)
        {
            if (presence == null)
            {
                throw new ArgumentNullException(nameof(presence));
            }

            if (presence.Equals(Current))
            {
                return;
            }

            Current = presence;
            Changed?.Invoke(presence);
        }
    }
}

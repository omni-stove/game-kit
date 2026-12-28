using System;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core
{
    public readonly struct LockOnWeapon
    {
        public LockOnWeapon(ShotPatternSpec shot, bool isReady)
        {
            Shot = shot ?? throw new ArgumentNullException(nameof(shot));
            IsReady = isReady;
        }

        // 届く距離を ShotReach でこの撃ち方から出すため、射程ではなく撃ち方を受ける。
        public ShotPatternSpec Shot { get; }

        public bool IsReady { get; }
    }
}

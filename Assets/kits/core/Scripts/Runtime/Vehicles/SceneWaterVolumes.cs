using System;
using GameKit.Core;

namespace GameKit.Runtime
{
    // 船が既定で読むシーンの水。水の部品はジャンルごとに違うので、ジャンルの kit が自分の水を Current に渡す。渡されなければ水は無い。
    public static class SceneWaterVolumes
    {
        private static IWaterVolumes _current = NoWaterVolumes.Instance;

        public static IWaterVolumes Current
        {
            get => _current;
            set => _current = value ?? throw new ArgumentNullException(nameof(value));
        }
    }
}

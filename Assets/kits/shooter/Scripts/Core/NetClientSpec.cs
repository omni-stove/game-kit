using GameKit.Core;

namespace Shooter.Core
{
    public sealed class NetClientSpec
    {
        public const int DefaultChatCapacity = 50;

        public const float DefaultNetStatsIntervalSeconds = 1f;

        public static NetClientSpec Default { get; } = new NetClientSpec();

        // チャット欄に残す行の数。超えると古い行から消える
        public int ChatCapacity { get; }

        // 回線の値 (GameSignals.NetStats) を出し直す間隔 (秒)
        public float NetStatsIntervalSeconds { get; }

        // 引数名は JSON の項目名と同じにして、例外の ParamName をそのまま項目名として返せるようにする (NetClientJson が返す)。
        public NetClientSpec(int chatCapacity = DefaultChatCapacity, float netStatsIntervalSeconds = DefaultNetStatsIntervalSeconds)
        {
            ChatCapacity = SpecGuard.AtLeast(chatCapacity, 1, nameof(chatCapacity));
            NetStatsIntervalSeconds = SpecGuard.PositiveFinite(netStatsIntervalSeconds, nameof(netStatsIntervalSeconds));
        }
    }
}

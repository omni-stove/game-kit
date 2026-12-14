using GameKit.Core;

namespace Shooter.Core
{
    public sealed class NetClientSpec
    {
        public const int DefaultChatCapacity = 50;

        public const float DefaultNetStatsIntervalSeconds = 1f;

        public const float DefaultPredictedEndDistance = 5f;

        public static NetClientSpec Default { get; } = new NetClientSpec();

        // チャット欄に残す行の数。超えると古い行から消える
        public int ChatCapacity { get; }

        // 回線の値 (GameSignals.NetStats) を出し直す間隔 (秒)
        public float NetStatsIntervalSeconds { get; }

        // 一度も見ていない弾の終わりの知らせを、自分の予測の弾の終わりとみなす、終わった所と予測の弾との距離の上限 (m)。
        // 予測の弾はサーバーの弾より往復の分だけ先を飛ぶので、狭すぎると自分の弾が消えずに残る
        public float PredictedEndDistance { get; }

        // 引数名は JSON の項目名と同じにして、例外の ParamName をそのまま項目名として返せるようにする (NetClientJson が返す)。
        public NetClientSpec(
            int chatCapacity = DefaultChatCapacity,
            float netStatsIntervalSeconds = DefaultNetStatsIntervalSeconds,
            float predictedEndDistance = DefaultPredictedEndDistance)
        {
            ChatCapacity = SpecGuard.AtLeast(chatCapacity, 1, nameof(chatCapacity));
            NetStatsIntervalSeconds = SpecGuard.PositiveFinite(netStatsIntervalSeconds, nameof(netStatsIntervalSeconds));
            PredictedEndDistance = SpecGuard.PositiveFinite(predictedEndDistance, nameof(predictedEndDistance));
        }
    }
}

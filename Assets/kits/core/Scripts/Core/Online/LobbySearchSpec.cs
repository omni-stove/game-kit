using System.Globalization;

namespace GameKit.Core
{
    // ロビーを探す間隔と待つ長さはゲームごとに替える値なので、LobbyLaunchOptions の定数にせずデータ (Tuning/lobby-search) から読む。
    public sealed class LobbySearchSpec
    {
        public const float DefaultQuickMatchIntervalSeconds = LobbyLaunchOptions.QuickMatchIntervalSeconds;

        public const float DefaultQuickMatchTimeoutSeconds = LobbyLaunchOptions.QuickMatchTimeoutSeconds;

        public const float DefaultJoinCodeTimeoutSeconds = LobbyLaunchOptions.JoinCodeTimeoutSeconds;

        public const float DefaultServerBrowserTimeoutSeconds = LobbyLaunchOptions.ServerBrowserTimeoutSeconds;

        public static LobbySearchSpec Default { get; } = new LobbySearchSpec();

        // 引数名は JSON の項目名と同じにして、例外の ParamName をそのまま項目名として返せるようにする (LobbySearchJson が返す)。
        // 間隔が待つ長さを超えるのを断らないのは、RetrySchedule がそれを 1 回だけ探す指定として受けるため。
        public LobbySearchSpec(
            float quickMatchIntervalSeconds = DefaultQuickMatchIntervalSeconds,
            float quickMatchTimeoutSeconds = DefaultQuickMatchTimeoutSeconds,
            float joinCodeTimeoutSeconds = DefaultJoinCodeTimeoutSeconds,
            float serverBrowserTimeoutSeconds = DefaultServerBrowserTimeoutSeconds)
        {
            QuickMatchIntervalSeconds = SpecGuard.PositiveFinite(quickMatchIntervalSeconds, nameof(quickMatchIntervalSeconds));
            QuickMatchTimeoutSeconds = SpecGuard.PositiveFinite(quickMatchTimeoutSeconds, nameof(quickMatchTimeoutSeconds));
            JoinCodeTimeoutSeconds = SpecGuard.PositiveFinite(joinCodeTimeoutSeconds, nameof(joinCodeTimeoutSeconds));
            ServerBrowserTimeoutSeconds = SpecGuard.PositiveFinite(serverBrowserTimeoutSeconds, nameof(serverBrowserTimeoutSeconds));
        }

        public float QuickMatchIntervalSeconds { get; }

        public float QuickMatchTimeoutSeconds { get; }

        public float JoinCodeTimeoutSeconds { get; }

        public float ServerBrowserTimeoutSeconds { get; }

        public override string ToString()
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "quickMatch={0}s/{1}s joinCode={2}s browser={3}s",
                QuickMatchIntervalSeconds,
                QuickMatchTimeoutSeconds,
                JoinCodeTimeoutSeconds,
                ServerBrowserTimeoutSeconds);
        }
    }
}

using System;
using System.Globalization;

namespace GameKit.Core
{
    // ロビーを探す間隔・待つ長さ・取る件数はゲームごとに替える値なので、LobbyLaunchOptions の定数にせずデータ (Tuning/lobby-search) から読む。
    public sealed class LobbySearchSpec
    {
        public const float DefaultQuickMatchIntervalSeconds = 5f;

        public const float DefaultQuickMatchTimeoutSeconds = 30f;

        public const float DefaultJoinCodeTimeoutSeconds = 15f;

        public const float DefaultServerBrowserTimeoutSeconds = 15f;

        public const int DefaultMaxSearchResults = 25;

        // クイックマッチと違って人が選ぶ一覧なので、1 つを選ぶ検索より多く取る。
        public const int DefaultMaxBrowserResults = 100;

        // 返らない ping (ICMP を落とすサーバー) を待ち続けず、測れなかったものとして一覧に出す。
        public const float DefaultServerPingTimeoutSeconds = 2f;

        // EOS_LOBBY_MAX_SEARCH_RESULTS に合わせてある。これを超える件数は EOS が断る。
        public const int MaxLobbySearchResults = 200;

        public static LobbySearchSpec Default { get; } = new LobbySearchSpec();

        // 引数名は JSON の項目名と同じにして、例外の ParamName をそのまま項目名として返せるようにする (LobbySearchJson が返す)。
        // 間隔が待つ長さを超えるのを断らないのは、RetrySchedule がそれを 1 回だけ探す指定として受けるため。
        public LobbySearchSpec(
            float quickMatchIntervalSeconds = DefaultQuickMatchIntervalSeconds,
            float quickMatchTimeoutSeconds = DefaultQuickMatchTimeoutSeconds,
            float joinCodeTimeoutSeconds = DefaultJoinCodeTimeoutSeconds,
            float serverBrowserTimeoutSeconds = DefaultServerBrowserTimeoutSeconds,
            int maxSearchResults = DefaultMaxSearchResults,
            int maxBrowserResults = DefaultMaxBrowserResults,
            float serverPingTimeoutSeconds = DefaultServerPingTimeoutSeconds)
        {
            QuickMatchIntervalSeconds = SpecGuard.PositiveFinite(quickMatchIntervalSeconds, nameof(quickMatchIntervalSeconds));
            QuickMatchTimeoutSeconds = SpecGuard.PositiveFinite(quickMatchTimeoutSeconds, nameof(quickMatchTimeoutSeconds));
            JoinCodeTimeoutSeconds = SpecGuard.PositiveFinite(joinCodeTimeoutSeconds, nameof(joinCodeTimeoutSeconds));
            ServerBrowserTimeoutSeconds = SpecGuard.PositiveFinite(serverBrowserTimeoutSeconds, nameof(serverBrowserTimeoutSeconds));
            MaxSearchResults = ResultCount(maxSearchResults, nameof(maxSearchResults));
            MaxBrowserResults = ResultCount(maxBrowserResults, nameof(maxBrowserResults));
            ServerPingTimeoutSeconds = SpecGuard.PositiveFinite(serverPingTimeoutSeconds, nameof(serverPingTimeoutSeconds));
        }

        public float QuickMatchIntervalSeconds { get; }

        public float QuickMatchTimeoutSeconds { get; }

        public float JoinCodeTimeoutSeconds { get; }

        public float ServerBrowserTimeoutSeconds { get; }

        // クイックマッチと参加コードの検索で 1 回に取るロビーの数
        public int MaxSearchResults { get; }

        // サーバー一覧の検索で 1 回に取るロビーの数
        public int MaxBrowserResults { get; }

        public float ServerPingTimeoutSeconds { get; }

        // 検索する側も同じ範囲を断るので、範囲は 1 か所に置く。
        public static int ResultCount(int value, string paramName)
        {
            if (value < 1 || value > MaxLobbySearchResults)
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be from 1 to " + MaxLobbySearchResults);
            }

            return value;
        }

        public override string ToString()
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "quickMatch={0}s/{1}s joinCode={2}s browser={3}s results={4}/{5} ping={6}s",
                QuickMatchIntervalSeconds,
                QuickMatchTimeoutSeconds,
                JoinCodeTimeoutSeconds,
                ServerBrowserTimeoutSeconds,
                MaxSearchResults,
                MaxBrowserResults,
                ServerPingTimeoutSeconds);
        }
    }
}

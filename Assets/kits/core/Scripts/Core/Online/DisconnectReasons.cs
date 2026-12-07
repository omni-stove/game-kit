using System;

namespace GameKit.Core
{
    // 接頭辞はゲームごとに変える。同じ接頭辞のゲーム同士は互いの切断理由を自分のものとして分けてしまうため。
    public sealed class DisconnectReasons
    {
        // UdpTransportOptions.DefaultProtocolMismatchReason と同じ接頭辞にし、既定どうしで断った理由を分けられるようにする。
        public const string DefaultPrefix = "game-kit:";

        public const string ServerStoppedCode = "server-stopped";

        public const string IdleKickedCode = "idle-kicked";

        public const string VoteKickedCode = "vote-kicked";

        public const string VersionMismatchCode = "version-mismatch:";

        public const string RejectedCode = "rejected:";

        public const string ProtocolMismatchDetail = "protocol-mismatch";

        public static readonly DisconnectReasons Default = new DisconnectReasons(DefaultPrefix);

        public DisconnectReasons(string prefix)
        {
            // 届いた理由は前後の空白を落としてから比べるので、空白で始まる・終わる接頭辞は一致しなくなる
            if (string.IsNullOrEmpty(prefix) || !string.Equals(prefix, prefix.Trim(), StringComparison.Ordinal))
            {
                throw new ArgumentException("a disconnect reason prefix must be non-empty with no surrounding whitespace", nameof(prefix));
            }

            Prefix = prefix;
            ServerStopped = prefix + ServerStoppedCode;
            IdleKicked = prefix + IdleKickedCode;
            VoteKicked = prefix + VoteKickedCode;
            VersionMismatchPrefix = prefix + VersionMismatchCode;
            RejectedPrefix = prefix + RejectedCode;
            ProtocolMismatch = RejectedPrefix + ProtocolMismatchDetail;
        }

        public string Prefix { get; }

        public string ServerStopped { get; }

        public string IdleKicked { get; }

        public string VoteKicked { get; }

        public string VersionMismatchPrefix { get; }

        public string RejectedPrefix { get; }

        public string ProtocolMismatch { get; }

        public string VersionMismatch(string serverVersion)
        {
            if (!ConnectionPayload.IsNormalizedVersion(serverVersion))
            {
                throw new ArgumentException("server version '" + serverVersion + "' is not a normalized build version", nameof(serverVersion));
            }

            return VersionMismatchPrefix + serverVersion;
        }

        public string Rejected(string detail)
        {
            if (!DisconnectNotice.IsValidDetail(detail))
            {
                throw new ArgumentException(
                    "rejection detail must be 1-" + DisconnectNotice.MaxDetailLength + " characters of [a-z0-9-]", nameof(detail));
            }

            return RejectedPrefix + detail;
        }
    }
}

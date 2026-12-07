using GameKit.Core;
using GameKit.Net;

namespace Shooter.Protocol
{
    public static class MatchProtocol
    {
        // メッセージの組み合わせの版をつなぐときに確かめるのは、個々のメッセージの版 (IMessage.Version) だけだと、
        // つないだ後に初めて読めない種類が届くまで食い違いに気付けないため。
        public const ushort Version = 47;

        // Game Kit の既定ではなくシューターの鍵にするのは、ほかのゲームのサーバーにつながらないようにするため。
        public const string ConnectionKey = "shooter-match";

        // EOS のソケット名もサーバーとクライアントで同じにする。既定 (EosTransportOptions.DefaultSocketName) にしないのは、
        // それだと既存のサーバーとクライアントのソケット名が変わり、互いにつながらなくなるため。
        public const string EosSocketName = "shooter";

        // Game Kit の既定 (DisconnectReasons.DefaultPrefix) にしないのは、それだと既存のサーバーとクライアントの切断理由が変わり、
        // 互いに送った理由を分けられなくなるため。
        public const string DisconnectReasonPrefix = "shooter:";

        public static readonly DisconnectReasons DisconnectReasons = new DisconnectReasons(DisconnectReasonPrefix);

        public const int MaxReasonBytes = 128;

        public const int MaxContentIdBytes = 64;

        public const int MaxChatBytes = 512;

        public const int MaxReportCommentBytes = 512;

        // 断った理由を DisconnectNotice.Classify が分けられるよう、シューターの切断理由の形で送らせる。
        public static UdpTransportOptions TransportOptions()
        {
            return new UdpTransportOptions
            {
                ConnectionKey = ConnectionKey,
                ProtocolMismatchReason = DisconnectReasons.ProtocolMismatch,
            };
        }

        public static EosTransportOptions EosOptions()
        {
            return new EosTransportOptions { SocketName = EosSocketName };
        }
    }
}

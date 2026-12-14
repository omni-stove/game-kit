using System;
using System.IO;
using GameKit.Net;

namespace Shooter.Protocol
{
    // core の ReplayRecorder・ReplayTransport に、シューターのプロトコル版と承認 (ConnectAcceptedMessage) の読み方を渡して作る。
    public static class MatchReplays
    {
        public static ReplayRecorder CreateRecorder(IMatchTransport inner, Stream output, string clientVersion, Action<string> log)
        {
            return new ReplayRecorder(inner, output, MatchProtocol.Version, AcceptanceReader(), clientVersion, log);
        }

        public static ReplayRecorder CreateRecorder(
            IMatchTransport inner,
            Stream output,
            string clientVersion,
            Action<string> log,
            Func<double> seconds,
            Func<DateTime> utcNow,
            int maxPendingEvents = ReplayRecorder.DefaultMaxPendingEvents)
        {
            return new ReplayRecorder(
                inner, output, MatchProtocol.Version, AcceptanceReader(), clientVersion, log, seconds, utcNow, maxPendingEvents);
        }

        public static ReplayTransport OpenPlayback(Stream input, Action<string> log)
        {
            return new ReplayTransport(input, MatchProtocol.Version, log);
        }

        // 読む道具を記録ごとに作るのは、記録を 2 つ同時に回しても読みかけの承認を取り合わないようにするため。
        public static ReplayAcceptanceReader AcceptanceReader()
        {
            var reader = new MessageReader(Array.Empty<byte>());
            var accepted = new ConnectAcceptedMessage();
            return (ArraySegment<byte> payload, out ReplayAcceptance acceptance) =>
            {
                acceptance = default;
                reader.Reset(payload);
                if (reader.ReadMessageId() != MessageIds.ConnectAccepted)
                {
                    return false;
                }

                reader.ReadMessageBody(accepted);
                reader.ExpectEnd();
                acceptance = new ReplayAcceptance(accepted.Map, accepted.TickRate, accepted.PlayerId);
                return true;
            };
        }
    }
}

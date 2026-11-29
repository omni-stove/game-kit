using System;
using GameKit.Core;
using GameKit.Net;
using Shooter.Protocol;

namespace Shooter.NetV2
{
    // 同じ相手への続けた通報を間引くのはサーバーの ServerReports なので、ここでは送れない値だけを止める。
    public sealed class ClientReports
    {
        private readonly Func<IMessage, bool> _send;
        private readonly Action<string> _log;
        private readonly ReportRequestMessage _request = new ReportRequestMessage();

        public ClientReports(Func<IMessage, bool> send, Action<string> log)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public bool Send(int participantId, ReportReason reason)
        {
            if (participantId < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(participantId), participantId, "participantId must not be negative");
            }

            if (!Enum.IsDefined(typeof(ReportReason), reason))
            {
                throw new ArgumentOutOfRangeException(nameof(reason), reason, "reason must be a defined ReportReason");
            }

            _request.TargetPlayerId = participantId;
            _request.Reason = reason;
            _request.Comment = string.Empty;
            var sent = _send(_request);
            _log(ReportLog.Sent(participantId, reason, sent));
            return sent;
        }
    }
}

using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Net;
using NUnit.Framework;
using Shooter.Protocol;

namespace Shooter.NetV2.Tests
{
    public sealed class ClientReportsTests
    {
        private static readonly string[] _sentLogs = { "[Report] sent target=4 reason=Cheating" };
        private static readonly string[] _notConnectedLogs = { "[Report] could not send target=4 reason=Spam (not connected)" };
        private readonly List<ReportRequestMessage> _sent = new List<ReportRequestMessage>();
        private readonly List<string> _logs = new List<string>();
        private bool _connected;

        [SetUp]
        public void SetUp()
        {
            _sent.Clear();
            _logs.Clear();
            _connected = true;
        }

        [Test]
        public void AReportIsSentAsAReportRequest()
        {
            var reports = new ClientReports(Send, _logs.Add);

            Assert.That(reports.Send(4, ReportReason.Cheating), Is.True);

            Assert.That(_sent.Count, Is.EqualTo(1));
            Assert.That(_sent[0].TargetPlayerId, Is.EqualTo(4));
            Assert.That(_sent[0].Reason, Is.EqualTo(ReportReason.Cheating));
            Assert.That(_sent[0].Comment, Is.Empty);
            Assert.That(_logs, Is.EqualTo(_sentLogs));
        }

        [Test]
        public void TheSentRequestFitsTheProtocol()
        {
            var reports = new ClientReports(Send, _logs.Add);
            reports.Send(0, ReportReason.Other);

            var writer = new MessageWriter();
            Assert.DoesNotThrow(() => writer.WriteMessage(_sent[0]));
        }

        [Test]
        public void RepeatedReportsAreAllSentForTheServerToThinOut()
        {
            var reports = new ClientReports(Send, _logs.Add);

            reports.Send(4, ReportReason.Cheating);
            reports.Send(4, ReportReason.Cheating);

            Assert.That(_sent.Count, Is.EqualTo(2));
        }

        [Test]
        public void WhenNotConnectedTheReportIsNotSentAndThatIsLogged()
        {
            _connected = false;
            var reports = new ClientReports(Send, _logs.Add);

            Assert.That(reports.Send(4, ReportReason.Spam), Is.False);
            Assert.That(_logs, Is.EqualTo(_notConnectedLogs));
        }

        [Test]
        public void EveryReasonIsSentAsItIs()
        {
            var reports = new ClientReports(Send, _logs.Add);

            foreach (var reason in Enum.GetValues<ReportReason>())
            {
                reports.Send(4, reason);
            }

            Assert.That(_sent.ConvertAll(request => request.Reason), Is.EqualTo(Enum.GetValues<ReportReason>()));
        }

        [Test]
        public void BadValuesAreRefusedBeforeSending()
        {
            var reports = new ClientReports(Send, _logs.Add);

            Assert.Throws<ArgumentOutOfRangeException>(() => reports.Send(-1, ReportReason.Cheating));
            Assert.Throws<ArgumentOutOfRangeException>(() => reports.Send(4, (ReportReason)99));
            Assert.That(_sent, Is.Empty);
            Assert.That(_logs, Is.Empty);
        }

        [Test]
        public void TheConstructorRejectsMissingArguments()
        {
            Assert.Throws<ArgumentNullException>(() => new ClientReports(null, _logs.Add));
            Assert.Throws<ArgumentNullException>(() => new ClientReports(Send, null));
        }

        private bool Send(IMessage message)
        {
            if (!_connected)
            {
                return false;
            }

            var request = (ReportRequestMessage)message;
            _sent.Add(new ReportRequestMessage { TargetPlayerId = request.TargetPlayerId, Reason = request.Reason, Comment = request.Comment });
            return true;
        }
    }
}

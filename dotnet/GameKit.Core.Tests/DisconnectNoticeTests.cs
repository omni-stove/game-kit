using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class DisconnectNoticeTests
    {
        private static readonly DisconnectReasons _reasons = DisconnectReasons.Default;

        private static DisconnectNotice Classify(string reason, bool wasConnected, string localVersion)
        {
            return DisconnectNotice.Classify(reason, wasConnected, localVersion, _reasons);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TheServerStoppedReasonMeansTheServerStopped(bool wasConnected)
        {
            var notice = Classify(_reasons.ServerStopped, wasConnected, "0.2.0");

            Assert.That(notice.Kind, Is.EqualTo(DisconnectKind.ServerStopped));
            Assert.That(notice.WasConnected, Is.EqualTo(wasConnected));
        }

        [Test]
        public void SurroundingWhitespaceIsIgnored()
        {
            var notice = Classify(" " + _reasons.ServerStopped + "\n", true, "0.2.0");

            Assert.That(notice.Kind, Is.EqualTo(DisconnectKind.ServerStopped));
        }

        [Test]
        public void AVersionMismatchNamesBothVersions()
        {
            var notice = Classify(_reasons.VersionMismatch("0.2.0"), false, "0.1.0");

            Assert.That(notice.Kind, Is.EqualTo(DisconnectKind.VersionMismatch));
            Assert.That(notice.ServerVersion, Is.EqualTo("0.2.0"));
            Assert.That(notice.LocalVersion, Is.EqualTo("0.1.0"));
        }

        [TestCase("game-kit:version-mismatch:")]
        [TestCase("game-kit:version-mismatch:<b>red</b>")]
        [TestCase("game-kit:version-mismatch:v0.2.0")]
        public void AnUnreadableServerVersionIsLeftOut(string reason)
        {
            var notice = Classify(reason, false, "0.1.0");

            Assert.That(notice.Kind, Is.EqualTo(DisconnectKind.VersionMismatch));
            Assert.That(notice.ServerVersion, Is.Null);
            Assert.That(notice.LocalVersion, Is.EqualTo("0.1.0"));
        }

        [Test]
        public void AnUnreadableLocalVersionIsLeftOut()
        {
            Assert.That(Classify(_reasons.VersionMismatch("0.2.0"), false, null).LocalVersion, Is.Null);
            Assert.That(Classify(_reasons.VersionMismatch("0.2.0"), false, "v0.1.0").LocalVersion, Is.Null);
            Assert.That(Classify(_reasons.ServerStopped, false, "0.1.0").LocalVersion, Is.Null, "only a version mismatch keeps it");
        }

        [Test]
        public void ARejectionKeepsAReadableDetail()
        {
            var notice = Classify(_reasons.Rejected("invalid-payload"), false, "0.2.0");

            Assert.That(notice.Kind, Is.EqualTo(DisconnectKind.Rejected));
            Assert.That(notice.Detail, Is.EqualTo("invalid-payload"));
        }

        [Test]
        public void ADrainingServerKeepsItsDetail()
        {
            var notice = Classify(_reasons.Rejected(DisconnectNotice.ServerDrainingDetail), false, "0.2.0");

            Assert.That(notice.Kind, Is.EqualTo(DisconnectKind.Rejected));
            Assert.That(notice.Detail, Is.EqualTo("server-draining"));
            Assert.That(notice.Describe(), Does.Contain("detail=server-draining"));
        }

        [TestCase(DisconnectNotice.BannedDetail, false, "game-kit:rejected:banned")]
        [TestCase(DisconnectNotice.KickedDetail, true, "game-kit:rejected:kicked")]
        public void AnAdminRemovalKeepsItsDetail(string detail, bool wasConnected, string reason)
        {
            Assert.That(_reasons.Rejected(detail), Is.EqualTo(reason));

            var notice = Classify(reason, wasConnected, "0.2.0");

            Assert.That(notice.Kind, Is.EqualTo(DisconnectKind.Rejected));
            Assert.That(notice.Detail, Is.EqualTo(detail));
            Assert.That(notice.WasConnected, Is.EqualTo(wasConnected));
        }

        [Test]
        public void ARejectionDropsAnUnreadableDetail()
        {
            var notice = Classify("game-kit:rejected:Not Allowed!", false, "0.2.0");

            Assert.That(notice.Kind, Is.EqualTo(DisconnectKind.Rejected));
            Assert.That(notice.Detail, Is.Null);
        }

        [Test]
        public void TheIdleKickedReasonMeansThePlayerWasIdle()
        {
            var notice = Classify(_reasons.IdleKicked, true, "0.2.0");

            Assert.That(_reasons.IdleKicked, Is.EqualTo("game-kit:idle-kicked"));
            Assert.That(notice.Kind, Is.EqualTo(DisconnectKind.IdleKicked));
            Assert.That(notice.WasConnected, Is.True);
            Assert.That(notice.Describe(), Is.EqualTo("kind=IdleKicked connected=True reason=\"game-kit:idle-kicked\""));
        }

        [Test]
        public void TheVoteKickedReasonMeansThePlayersVotedThePlayerOut()
        {
            var notice = Classify(" " + _reasons.VoteKicked + "\n", true, "0.2.0");

            Assert.That(_reasons.VoteKicked, Is.EqualTo("game-kit:vote-kicked"));
            Assert.That(notice.Kind, Is.EqualTo(DisconnectKind.VoteKicked));
            Assert.That(notice.WasConnected, Is.True);
            Assert.That(notice.Detail, Is.Null);
            Assert.That(notice.ServerVersion, Is.Null);
            Assert.That(notice.Describe(), Is.EqualTo("kind=VoteKicked connected=True reason=\" game-kit:vote-kicked\n\""));
        }

        [Test]
        public void AVoteKickIsToldApartFromAnAdminKick()
        {
            var vote = Classify(_reasons.VoteKicked, true, "0.2.0");
            var admin = Classify(_reasons.Rejected(DisconnectNotice.KickedDetail), true, "0.2.0");

            Assert.That(vote.Kind, Is.EqualTo(DisconnectKind.VoteKicked));
            Assert.That(admin.Kind, Is.EqualTo(DisconnectKind.Rejected));
            Assert.That(admin.Detail, Is.EqualTo(DisconnectNotice.KickedDetail));
        }

        [Test]
        public void TheDisconnectKindsKeepTheOrderTheyWereAddedIn()
        {
            Assert.That((int)DisconnectKind.IdleKicked, Is.EqualTo(4));
            Assert.That((int)DisconnectKind.VoteKicked, Is.EqualTo(5));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("Disconnected due to host shutting down.")]
        [TestCase("game-kit:idle-kicked:extra")]
        [TestCase("game-kit:vote-kicked:extra")]
        [TestCase("GAME-KIT:VOTE-KICKED")]
        [TestCase("game-kit:something-new")]
        [TestCase("FPS:SERVER-STOPPED")]
        [TestCase("shooter:server-stopped")]
        public void WithoutAKnownCodeAConnectedClientTimedOut(string reason)
        {
            var notice = Classify(reason, true, "0.2.0");

            Assert.That(notice.Kind, Is.EqualTo(DisconnectKind.TimedOut));
            Assert.That(notice.RawReason, Is.EqualTo(reason ?? ""));
        }

        [Test]
        public void WithoutAKnownCodeAClientThatNeverConnectedTimedOutBeforeConnecting()
        {
            var notice = Classify(null, false, "0.2.0");

            Assert.That(notice.Kind, Is.EqualTo(DisconnectKind.TimedOut));
            Assert.That(notice.WasConnected, Is.False);
        }

        [Test]
        public void DescribeListsWhatWasReceived()
        {
            var notice = Classify(_reasons.VersionMismatch("0.2.0"), false, "0.1.0");

            Assert.That(notice.Describe(), Is.EqualTo(
                "kind=VersionMismatch connected=False server-version=0.2.0 reason=\"game-kit:version-mismatch:0.2.0\""));
            Assert.That(Classify("", true, "0.1.0").Describe(), Is.EqualTo("kind=TimedOut connected=True"));
        }

        [Test]
        public void ReasonBuildersRejectWhatTheClientCouldNotRead()
        {
            Assert.Throws<ArgumentException>(() => _reasons.VersionMismatch("v0.2.0"));
            Assert.Throws<ArgumentException>(() => _reasons.VersionMismatch(null));
            Assert.Throws<ArgumentException>(() => _reasons.Rejected(""));
            Assert.Throws<ArgumentException>(() => _reasons.Rejected("Upper"));
            Assert.Throws<ArgumentException>(() => _reasons.Rejected(new string('a', DisconnectNotice.MaxDetailLength + 1)));
        }

        [Test]
        public void TheDefaultPrefixIsTheOneTheUdpTransportRejectsWith()
        {
            Assert.That(DisconnectReasons.Default.Prefix, Is.EqualTo("game-kit:"));
            Assert.That(DisconnectReasons.Default.ProtocolMismatch, Is.EqualTo(GameKit.Net.UdpTransportOptions.DefaultProtocolMismatchReason));
            Assert.That(
                Classify(GameKit.Net.UdpTransportOptions.DefaultProtocolMismatchReason, false, "0.2.0").Detail,
                Is.EqualTo(DisconnectReasons.ProtocolMismatchDetail));
        }

        [Test]
        public void AGameClassifiesReasonsWithItsOwnPrefix()
        {
            var racing = new DisconnectReasons("racing:");

            Assert.That(racing.ServerStopped, Is.EqualTo("racing:server-stopped"));
            Assert.That(racing.Rejected(DisconnectNotice.BannedDetail), Is.EqualTo("racing:rejected:banned"));
            Assert.That(racing.VersionMismatch("0.2.0"), Is.EqualTo("racing:version-mismatch:0.2.0"));
            Assert.That(racing.ProtocolMismatch, Is.EqualTo("racing:rejected:protocol-mismatch"));

            Assert.That(DisconnectNotice.Classify("racing:server-stopped", true, "0.2.0", racing).Kind, Is.EqualTo(DisconnectKind.ServerStopped));
            Assert.That(DisconnectNotice.Classify("racing:idle-kicked", true, "0.2.0", racing).Kind, Is.EqualTo(DisconnectKind.IdleKicked));
            Assert.That(DisconnectNotice.Classify("racing:vote-kicked", true, "0.2.0", racing).Kind, Is.EqualTo(DisconnectKind.VoteKicked));
            Assert.That(DisconnectNotice.Classify("racing:rejected:banned", true, "0.2.0", racing).Detail, Is.EqualTo("banned"));
            Assert.That(DisconnectNotice.Classify("racing:version-mismatch:0.3.0", false, "0.2.0", racing).ServerVersion, Is.EqualTo("0.3.0"));
            Assert.That(DisconnectNotice.Classify(_reasons.ServerStopped, true, "0.2.0", racing).Kind, Is.EqualTo(DisconnectKind.TimedOut));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" racing:")]
        [TestCase("racing: ")]
        public void APrefixThatCouldNeverMatchIsRefused(string prefix)
        {
            Assert.Throws<ArgumentException>(() => new DisconnectReasons(prefix));
        }

        [Test]
        public void ClassifyNeedsReasons()
        {
            Assert.Throws<ArgumentNullException>(() => DisconnectNotice.Classify("game-kit:server-stopped", true, "0.2.0", null));
        }
    }
}

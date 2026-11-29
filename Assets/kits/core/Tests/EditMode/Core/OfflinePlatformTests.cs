using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class OfflinePlatformTests
    {
        private static readonly string[] _expectedNoPlatformReasons = { "no-platform" };

        [Test]
        public void OwnershipAnswersFromTheJsonList()
        {
            IPlatformOwnership ownership = new OfflinePlatformOwnership(
                PlatformOwnershipJson.Parse("{\"owned\": [\"dlc-maps\"]}", "ownership.json"));

            Assert.That(Check(ownership, "dlc-maps"), Is.EqualTo((true, (string)null)));
            Assert.That(Check(ownership, " dlc-maps "), Is.EqualTo((true, (string)null)), "the asked id is trimmed like the listed ids");
            Assert.That(Check(ownership, "dlc-skins"), Is.EqualTo((false, (string)null)));
        }

        [Test]
        public void OwnershipWithoutASpecOwnsNothing()
        {
            var ownership = new OfflinePlatformOwnership();

            Assert.That(ownership.Spec, Is.SameAs(PlatformOwnershipSpec.Default));
            Assert.That(Check(ownership, "dlc-maps"), Is.EqualTo((false, (string)null)));
        }

        [Test]
        public void OwnershipRefusesABlankProductOrNoCallback()
        {
            var ownership = new OfflinePlatformOwnership();

            Assert.Throws<ArgumentException>(() => ownership.Check(" ", (owned, error) => { }));
            Assert.Throws<ArgumentException>(() => ownership.Check(null, (owned, error) => { }));
            Assert.Throws<ArgumentNullException>(() => ownership.Check("dlc-maps", null));
        }

        [Test]
        public void ReceivedInvitesWaitUntilAcceptedOrDeclined()
        {
            var invites = new OfflinePlatformInvites();
            var heard = new List<PlatformInvite>();
            invites.Received += heard.Add;
            var first = new PlatformInvite("invite-1", "friend-a", "session-x");
            var second = new PlatformInvite("invite-2", "friend-b", "session-y");

            Assert.That(invites.Receive(first), Is.True);
            Assert.That(invites.Receive(second), Is.True);

            Assert.That(heard, Is.EqualTo(new[] { first, second }));
            Assert.That(invites.Pending, Is.EqualTo(new[] { first, second }));

            Assert.That(invites.Accept("invite-1"), Is.SameAs(first));
            Assert.That(invites.Pending, Is.EqualTo(new[] { second }));
            Assert.That(invites.Accept("invite-1"), Is.Null, "an accepted invite is gone");

            Assert.That(invites.Decline("invite-2"), Is.True);
            Assert.That(invites.Decline("invite-2"), Is.False);
            Assert.That(invites.Pending, Is.Empty);
            Assert.That(invites.Accept(null), Is.Null);
        }

        [Test]
        public void TheSameInviteReceivedTwiceIsKeptAndToldOnce()
        {
            var invites = new OfflinePlatformInvites();
            var heard = 0;
            invites.Received += invite => heard++;

            Assert.That(invites.Receive(new PlatformInvite("invite-1", "friend-a", "session-x")), Is.True);
            Assert.That(invites.Receive(new PlatformInvite("invite-1", "friend-a", "session-x")), Is.False);

            Assert.That(heard, Is.EqualTo(1));
            Assert.That(invites.Pending.Count, Is.EqualTo(1));
        }

        [Test]
        public void AnInviteNeedsEveryId()
        {
            var invite = new PlatformInvite(" invite-1 ", "friend-a", "session-x");

            Assert.That(invite.Id, Is.EqualTo("invite-1"));
            Assert.That(invite.FromUserId, Is.EqualTo("friend-a"));
            Assert.That(invite.SessionId, Is.EqualTo("session-x"));
            Assert.That(Assert.Throws<ArgumentException>(() => new PlatformInvite("", "friend-a", "session-x")).ParamName, Is.EqualTo("id"));
            Assert.That(Assert.Throws<ArgumentException>(() => new PlatformInvite("invite-1", null, "session-x")).ParamName, Is.EqualTo("fromUserId"));
            Assert.That(Assert.Throws<ArgumentException>(() => new PlatformInvite("invite-1", "friend-a", " ")).ParamName, Is.EqualTo("sessionId"));
            Assert.Throws<ArgumentNullException>(() => new OfflinePlatformInvites().Receive(null));
        }

        [Test]
        public void SendingAnInviteOfflineFailsWithAReason()
        {
            var invites = new OfflinePlatformInvites();
            var reasons = new List<string>();

            invites.Send("friend-a", "session-x", reasons.Add);

            Assert.That(reasons, Is.EqualTo(_expectedNoPlatformReasons));
            Assert.That(OfflinePlatformInvites.NoPlatformReason, Is.EqualTo("no-platform"));
            Assert.That(invites.Pending, Is.Empty);
            Assert.Throws<ArgumentException>(() => invites.Send(" ", "session-x", reasons.Add));
            Assert.Throws<ArgumentException>(() => invites.Send("friend-a", null, reasons.Add));
            Assert.Throws<ArgumentNullException>(() => invites.Send("friend-a", "session-x", null));
        }

        [Test]
        public void PresenceUpdatesOnlyWhenItChanges()
        {
            var presence = new OfflinePlatformPresence();
            var heard = new List<PlatformPresence>();
            presence.Changed += heard.Add;
            var inMatch = new PlatformPresence("presence.inMatch", new Dictionary<string, string> { { "map", "harbor" }, { "score", "3" } });

            Assert.That(presence.Current, Is.SameAs(PlatformPresence.None));

            presence.Set(inMatch);
            presence.Set(new PlatformPresence("presence.inMatch", new Dictionary<string, string> { { "score", "3" }, { "map", "harbor" } }));

            Assert.That(heard, Is.EqualTo(new[] { inMatch }), "the same key and values is not a change");
            Assert.That(presence.Current, Is.SameAs(inMatch));
            Assert.That(presence.Current.StatusKey, Is.EqualTo("presence.inMatch"));
            Assert.That(presence.Current.ValueOf("map"), Is.EqualTo("harbor"));
            Assert.That(presence.Current.ValueOf("mode"), Is.Null);

            var scored = new PlatformPresence("presence.inMatch", new Dictionary<string, string> { { "map", "harbor" }, { "score", "4" } });
            presence.Set(scored);
            presence.Set(PlatformPresence.None);

            Assert.That(heard, Is.EqualTo(new[] { inMatch, scored, PlatformPresence.None }));
            Assert.That(presence.Current.IsNone, Is.True);
            Assert.Throws<ArgumentNullException>(() => presence.Set(null));
        }

        [Test]
        public void PresenceKeepsItsOwnCopyOfTheValues()
        {
            var values = new Dictionary<string, string> { { " map ", "harbor" } };
            var presence = new PlatformPresence(" presence.inMatch ", values);
            values["map"] = "desert";

            Assert.That(presence.StatusKey, Is.EqualTo("presence.inMatch"));
            Assert.That(presence.Values.Count, Is.EqualTo(1));
            Assert.That(presence.ValueOf("map"), Is.EqualTo("harbor"));
            Assert.That(PlatformPresence.None.StatusKey, Is.EqualTo(string.Empty));
            Assert.That(PlatformPresence.None.Values, Is.Empty);
        }

        [Test]
        public void PresenceRefusesValuesItCannotShow()
        {
            Assert.That(
                Assert.Throws<ArgumentException>(() => new PlatformPresence(null, new Dictionary<string, string> { { "map", "harbor" } })).ParamName,
                Is.EqualTo("values"));
            Assert.Throws<ArgumentException>(() => new PlatformPresence("presence.inMatch", new Dictionary<string, string> { { " ", "harbor" } }));
            Assert.Throws<ArgumentException>(() => new PlatformPresence("presence.inMatch", new Dictionary<string, string> { { "map", null } }));
            Assert.Throws<ArgumentException>(
                () => new PlatformPresence("presence.inMatch", new Dictionary<string, string> { { "map", "harbor" }, { "map ", "desert" } }));
        }

        private static (bool Owned, string Error) Check(IPlatformOwnership ownership, string productId)
        {
            var answers = new List<(bool, string)>();
            ownership.Check(productId, (owned, error) => answers.Add((owned, error)));

            // オフライン実装はその場で返すので、呼び戻しが 1 度だけ来たことまでここで確かめる。
            Assert.That(answers.Count, Is.EqualTo(1));
            return answers[0];
        }
    }
}

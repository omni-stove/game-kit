using System;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.NetV2.Tests
{
    public sealed class ClientPartyStatusTests
    {
        private const string _self = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string _friend = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

        [Test]
        public void OutsideAPartyNothingIsShown()
        {
            var shown = ClientPartyStatus.Of(PartyPhase.None, null, _self, null, null, PartyState.Idle, PartyError.None);

            Assert.That(shown, Is.EqualTo(new PartyStatus(PartyStage.None, null, null, false)));
            Assert.That(ClientPartyStatus.None, Is.EqualTo(default(PartyStatus)));
        }

        [Test]
        public void OutsideAPartyTheReasonItEndedIsKept()
        {
            var shown = ClientPartyStatus.Of(PartyPhase.None, null, _self, null, null, PartyState.Idle, PartyError.Removed);

            Assert.That(shown.Stage, Is.EqualTo(PartyStage.None));
            Assert.That(shown.Error, Is.EqualTo(PartyError.Removed));
        }

        [TestCase(PartyPhase.Joining, PartyStage.Joining)]
        [TestCase(PartyPhase.Leaving, PartyStage.Leaving)]
        public void JoiningAndLeavingShowNoMembersYet(PartyPhase phase, PartyStage stage)
        {
            var shown = ClientPartyStatus.Of(phase, "party-1", _self, new[] { _self }, _self, PartyState.Idle, PartyError.None);

            Assert.That(shown.Stage, Is.EqualTo(stage));
            Assert.That(shown.Members, Is.Empty);
            Assert.That(shown.HasInviteCode, Is.False);
            Assert.That(shown.IsLocalLeader, Is.False);
            Assert.That(shown.Error, Is.EqualTo(PartyError.None));
        }

        [Test]
        public void InAPartyTheMembersLeaderAndInviteCodeAreShown()
        {
            var shown = InParty(_self, PartyState.Idle, _self, _friend);

            Assert.That(shown.Stage, Is.EqualTo(PartyStage.InParty));
            Assert.That(shown.IsInParty, Is.True);
            Assert.That(shown.Members, Is.EqualTo(new[] { new PartyMember(_self, true), new PartyMember(_friend, false) }));
            Assert.That(shown.InviteCode, Is.EqualTo("party-1"));
            Assert.That(shown.IsLocalLeader, Is.True);
        }

        [Test]
        public void AFollowerIsNotTheLocalLeader()
        {
            var shown = InParty(_friend, PartyState.Idle, _self, _friend);

            Assert.That(shown.IsLocalLeader, Is.False);
            Assert.That(shown.Members[0].IsLeader, Is.False);
            Assert.That(shown.Members[1].IsLeader, Is.True);
        }

        [TestCase(PartyState.Idle, PartyStage.InParty)]
        [TestCase(PartyState.Searching, PartyStage.Searching)]
        [TestCase(PartyState.InMatch, PartyStage.InMatch)]
        public void TheLeaderStateBecomesTheStage(PartyState state, PartyStage stage)
        {
            Assert.That(InParty(_self, state, _self).Stage, Is.EqualTo(stage));
            Assert.That(ClientPartyStatus.StageOf(state), Is.EqualTo(stage));
        }

        [Test]
        public void ALeaderNotInTheMemberListIsNotShownAsLeading()
        {
            var shown = InParty(_self, PartyState.Idle, _friend);

            Assert.That(shown.IsLocalLeader, Is.False);
            Assert.That(shown.Members, Is.EqualTo(new[] { new PartyMember(_friend, false) }));
        }

        [Test]
        public void ALobbyIdThatIsNoInviteCodeIsLeftOut()
        {
            var shown = ClientPartyStatus.Of(PartyPhase.InParty, "has space", _self, new[] { _self }, _self, PartyState.Idle, PartyError.None);

            Assert.That(shown.HasInviteCode, Is.False);
            Assert.That(shown.Members, Has.Count.EqualTo(1));
        }

        [Test]
        public void UnknownValuesAreRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                ClientPartyStatus.Of((PartyPhase)9, null, _self, null, null, PartyState.Idle, PartyError.None));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClientPartyStatus.StageOf((PartyState)9));
        }

        private static PartyStatus InParty(string leader, PartyState state, params string[] members)
        {
            return ClientPartyStatus.Of(PartyPhase.InParty, "party-1", _self, members, leader, state, PartyError.None);
        }
    }
}

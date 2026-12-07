using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class VoiceRoomJoinsTests
    {
        private const string _lobby = "match-lobby";
        private const string _other = "other-lobby";

        [Test]
        public void TheReplyToTheCurrentJoinIsCurrent()
        {
            var joins = new VoiceRoomJoins();
            var ticket = joins.Begin(_lobby);

            Assert.That(joins.Joining, Is.True);
            Assert.That(joins.Finish(ticket, _lobby, true), Is.EqualTo(VoiceRoomReply.Current));
            Assert.That(joins.Joining, Is.False);
            Assert.Throws<InvalidOperationException>(() => joins.Begin(_lobby), "still in the room until released");
        }

        [Test]
        public void AnOldJoinedReplyDoesNotLeaveTheRoomOfARejoinToTheSameLobby()
        {
            var joins = new VoiceRoomJoins();
            var first = joins.Begin(_lobby);
            joins.Release();
            var second = joins.Begin(_lobby);

            Assert.That(second, Is.Not.EqualTo(first));
            Assert.That(joins.Finish(first, _lobby, true), Is.EqualTo(VoiceRoomReply.Ignore), "the rejoin is still waiting");
            Assert.That(joins.Joining, Is.True, "the old reply does not finish the rejoin");
            Assert.That(joins.Finish(second, _lobby, true), Is.EqualTo(VoiceRoomReply.Current));
        }

        [Test]
        public void AnOldJoinedReplyAfterTheRejoinIsAnsweredDoesNotLeaveEither()
        {
            var joins = new VoiceRoomJoins();
            var first = joins.Begin(_lobby);
            joins.Release();
            var second = joins.Begin(_lobby);

            Assert.That(joins.Finish(second, _lobby, true), Is.EqualTo(VoiceRoomReply.Current));
            Assert.That(joins.Finish(first, _lobby, true), Is.EqualTo(VoiceRoomReply.Ignore));
        }

        [Test]
        public void AnOldJoinedReplyLeavesWhenNoJoinWantsThatRoom()
        {
            var joins = new VoiceRoomJoins();
            var left = joins.Begin(_lobby);
            joins.Release();

            Assert.That(joins.Finish(left, _lobby, true), Is.EqualTo(VoiceRoomReply.Leave));

            var moved = joins.Begin(_lobby);
            joins.Release();
            joins.Begin(_other);
            Assert.That(joins.Finish(moved, _lobby, true), Is.EqualTo(VoiceRoomReply.Leave), "the new join is for another lobby");
        }

        [Test]
        public void AnOldFailedReplyIsIgnored()
        {
            var joins = new VoiceRoomJoins();
            var first = joins.Begin(_lobby);
            joins.Release();

            Assert.That(joins.Finish(first, _lobby, false), Is.EqualTo(VoiceRoomReply.Ignore));
        }

        [Test]
        public void AFailedCurrentJoinLeavesTheRoomAnOldJoinEntered()
        {
            var joins = new VoiceRoomJoins();
            var first = joins.Begin(_lobby);
            joins.Release();
            var second = joins.Begin(_lobby);

            Assert.That(joins.Finish(first, _lobby, true), Is.EqualTo(VoiceRoomReply.Ignore));
            Assert.That(joins.Finish(second, _lobby, false), Is.EqualTo(VoiceRoomReply.CurrentFailedLeave));
            Assert.That(joins.Begin(_lobby), Is.GreaterThan(second));
        }

        [Test]
        public void ReleaseReturnsTheLobbyOfAnIgnoredOldJoinedReply()
        {
            var joins = new VoiceRoomJoins();
            var first = joins.Begin(_lobby);
            joins.Release();
            var second = joins.Begin(_lobby);

            Assert.That(joins.Finish(first, _lobby, true), Is.EqualTo(VoiceRoomReply.Ignore));
            Assert.That(joins.Release(), Is.EqualTo(_lobby));
            Assert.That(joins.Finish(second, _lobby, false), Is.EqualTo(VoiceRoomReply.Ignore));
            Assert.That(joins.Release(), Is.Null);
        }

        [Test]
        public void AFailedCurrentJoinWithoutAnOldJoinedReplyIsPlainlyCurrent()
        {
            var joins = new VoiceRoomJoins();
            var first = joins.Begin(_lobby);
            joins.Release();
            var second = joins.Begin(_lobby);

            Assert.That(joins.Finish(first, _lobby, false), Is.EqualTo(VoiceRoomReply.Ignore));
            Assert.That(joins.Finish(second, _lobby, false), Is.EqualTo(VoiceRoomReply.Current));
        }

        [Test]
        public void AFailedCurrentJoinFreesTheRoomForTheNextJoin()
        {
            var joins = new VoiceRoomJoins();
            var ticket = joins.Begin(_lobby);

            Assert.That(joins.Finish(ticket, _lobby, false), Is.EqualTo(VoiceRoomReply.Current));
            Assert.That(joins.Begin(_lobby), Is.GreaterThan(ticket));
        }

        [Test]
        public void JoiningWithoutALobbyIsRejected()
        {
            var joins = new VoiceRoomJoins();

            Assert.Throws<ArgumentException>(() => joins.Begin(string.Empty));
        }
    }
}

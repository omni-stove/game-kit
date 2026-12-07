using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class VoiceRosterTests
    {
        private const string _alice = "0123456789abcdef0123456789abcdef";
        private const string _bob = "fedcba9876543210fedcba9876543210";

        private VoiceRoster _roster;
        private int _changes;

        [SetUp]
        public void SetUp()
        {
            _roster = new VoiceRoster();
            _changes = 0;
            _roster.Changed += () => _changes++;
        }

        [Test]
        public void ApplyReplacesTheWholeRosterWithOneChange()
        {
            _roster.Set(_bob, 9, true);
            _changes = 0;

            _roster.Apply(Message((1, _alice), (2, _bob)));

            Assert.That(_changes, Is.EqualTo(1));
            Assert.That(_roster.Count, Is.EqualTo(2));
            Assert.That(_roster.TryGetPlayerId(_alice, out var alice), Is.True);
            Assert.That(alice, Is.EqualTo(1));
            Assert.That(_roster.TryGetPlayerId(_bob.ToUpperInvariant(), out var bob), Is.True);
            Assert.That(bob, Is.EqualTo(2));
        }

        [Test]
        public void TheSameRosterAgainIsNotAChange()
        {
            _roster.Apply(Message((1, _alice), (2, _bob)));
            _changes = 0;

            _roster.Apply(Message((2, _bob), (1, _alice)));

            Assert.That(_changes, Is.Zero);
        }

        [Test]
        public void ADroppedOrMovedEntryIsAChange()
        {
            _roster.Apply(Message((1, _alice), (2, _bob)));
            _changes = 0;

            _roster.Apply(Message((1, _alice)));
            Assert.That(_changes, Is.EqualTo(1));
            Assert.That(_roster.TryGetPlayerId(_bob, out _), Is.False);

            _roster.Apply(Message((3, _alice)));
            Assert.That(_changes, Is.EqualTo(2));
            Assert.That(_roster.TryGetPlayerId(_alice, out var playerId), Is.True);
            Assert.That(playerId, Is.EqualTo(3));
        }

        [Test]
        public void AnEmptyRosterClearsEveryone()
        {
            _roster.Apply(Message((1, _alice)));

            _roster.Apply(Message());

            Assert.That(_roster.Count, Is.Zero);
            Assert.That(_changes, Is.EqualTo(2));
            Assert.Throws<ArgumentNullException>(() => _roster.Apply(null));
        }

        [Test]
        public void ApplyKeepsWhetherEachIdWasVerifiedAndAChangeOfItIsAChange()
        {
            var message = new TestVoiceRoster().Add(1, _alice, true).Add(2, _bob, false);
            _roster.Apply(message);

            Assert.That(_roster.IsVerified(_alice), Is.True);
            Assert.That(_roster.IsVerified(_bob), Is.False);
            Assert.That(_roster.TryGetPlayerId(_bob, out _), Is.True, "an unverified id still routes the voice");

            _changes = 0;
            _roster.Apply(Message((1, _alice), (2, _bob)));

            Assert.That(_changes, Is.EqualTo(1));
            Assert.That(_roster.IsVerified(_bob), Is.True);
        }

        // 数と中身が同じでも、同じ人が 2 度あると置き換えた結果が変わるので、「同じなので変えない」で通さない
        [Test]
        public void ARosterThatRepeatsAnIdIsRefusedAndLeavesTheRosterAsItWas()
        {
            _roster.Apply(Message((1, _alice), (2, _bob)));
            _changes = 0;

            Assert.Throws<ArgumentException>(() => _roster.Apply(Message((1, _alice), (1, _alice.ToUpperInvariant()))));

            Assert.That(_changes, Is.Zero);
            Assert.That(_roster.Count, Is.EqualTo(2));
            Assert.That(_roster.TryGetPlayerId(_bob, out var bob), Is.True);
            Assert.That(bob, Is.EqualTo(2));
        }

        [Test]
        public void ARosterWithAMissingIdOrANegativePlayerIsRefused()
        {
            _roster.Apply(Message((1, _alice)));
            _changes = 0;

            Assert.Throws<ArgumentException>(() => _roster.Apply(Message((2, _bob), (3, null))));
            Assert.Throws<ArgumentException>(() => _roster.Apply(Message((2, _bob), (3, ""))));
            Assert.Throws<ArgumentException>(() => _roster.Apply(Message((-1, _bob))));

            Assert.That(_changes, Is.Zero);
            Assert.That(_roster.Count, Is.EqualTo(1));
            Assert.That(_roster.TryGetPlayerId(_bob, out _), Is.False);
        }

        private static TestVoiceRoster Message(params (int PlayerId, string UserId)[] entries)
        {
            return TestVoiceRoster.Of(entries);
        }
    }
}

using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed class IcmpServerPingerTests
    {
        private readonly List<int?> _answers = new List<int?>();
        private float _now;

        [SetUp]
        public void SetUp()
        {
            _answers.Clear();
            _now = 0f;
        }

        [Test]
        public void AnAddressThatCannotBePingedIsAnsweredWithNothingOnTheNextTick()
        {
            using (var pinger = new IcmpServerPinger(1f, () => _now))
            {
                pinger.Ping("", _answers.Add);
                Assert.That(_answers, Is.Empty, "the answer is not given inside Ping");
                Assert.That(pinger.PendingCount, Is.EqualTo(1));

                pinger.Tick();

                Assert.That(_answers, Is.EqualTo(new int?[] { null }));
                Assert.That(pinger.PendingCount, Is.Zero);
            }
        }

        [Test]
        public void CancellingDropsTheAnswersNotGivenYet()
        {
            using (var pinger = new IcmpServerPinger(1f, () => _now))
            {
                pinger.Ping(" ", _answers.Add);

                pinger.CancelAll();
                pinger.Tick();

                Assert.That(_answers, Is.Empty);
                Assert.That(pinger.PendingCount, Is.Zero);
            }
        }

        [Test]
        public void ADisposedPingerRefusesToPing()
        {
            var pinger = new IcmpServerPinger(1f, () => _now);
            pinger.Dispose();

            Assert.Throws<ObjectDisposedException>(() => pinger.Ping("", _answers.Add));
        }

        [Test]
        public void TheTimeoutMustBePositiveAndTheClockGiven()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new IcmpServerPinger(0f, () => _now));
            Assert.Throws<ArgumentOutOfRangeException>(() => new IcmpServerPinger(float.PositiveInfinity, () => _now));
            Assert.Throws<ArgumentNullException>(() => new IcmpServerPinger(1f, null));
        }

        [Test]
        public void TheSearchSpecMustBeGiven()
        {
            Assert.Throws<ArgumentNullException>(() => new IcmpServerPinger((GameKit.Core.LobbySearchSpec)null));
        }
    }
}

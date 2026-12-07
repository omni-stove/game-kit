using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class SingleFlightTests
    {
        private SingleFlight<string> _flight;
        private List<Action<string, string>> _finishes;
        private int _cancels;

        [SetUp]
        public void SetUp()
        {
            _flight = new SingleFlight<string>();
            _finishes = new List<Action<string, string>>();
            _cancels = 0;
        }

        private Action Start(Action<string, string> finish)
        {
            _finishes.Add(finish);
            return () => _cancels++;
        }

        [Test]
        public void TwoWaitersForTheSameExpirationShareOneRun()
        {
            var answers = new List<string>();

            _flight.Join(Start, (user, error) => answers.Add("account " + user));
            _flight.Join(Start, (user, error) => answers.Add("lobby " + user));

            Assert.That(_finishes, Has.Count.EqualTo(1));
            Assert.That(_flight.Running, Is.True);

            _finishes[0]("user-1", null);

            Assert.That(answers, Is.EqualTo(Names("account user-1", "lobby user-1")));
            Assert.That(_flight.Running, Is.False);
        }

        [Test]
        public void TheNextExpirationStartsANewRun()
        {
            _flight.Join(Start, (_, _) => { });
            _finishes[0]("user-1", null);

            _flight.Join(Start, (_, _) => { });

            Assert.That(_finishes, Has.Count.EqualTo(2));
        }

        [Test]
        public void ALeavingWaiterIsNotAnsweredAndDoesNotStopTheRun()
        {
            var answers = new List<string>();
            var lobby = _flight.Join(Start, (_, _) => answers.Add("lobby"));
            _flight.Join(Start, (_, _) => answers.Add("account"));

            lobby.Leave();

            Assert.That(_cancels, Is.Zero);
            _finishes[0]("user-1", null);
            Assert.That(answers, Is.EqualTo(Names("account")));
        }

        [Test]
        public void CancellingStopsTheRunAndDropsItsAnswer()
        {
            var errors = new List<string>();
            _flight.Join(Start, (_, e) => errors.Add(e));
            _flight.Join(Start, (_, e) => errors.Add(e));

            _flight.Cancel();
            _finishes[0]("user-1", null);

            Assert.That(_cancels, Is.EqualTo(1));
            Assert.That(errors, Is.EqualTo(Names("cancelled", "cancelled")), "every waiter is told, the late answer is dropped");
            Assert.That(_flight.Running, Is.False);

            _flight.Cancel();
            Assert.That(_cancels, Is.EqualTo(1), "nothing is running");
        }

        [Test]
        public void ARunThatFinishesWhileStartingIsNotCancelledLater()
        {
            string error = null;
            _flight.Join(finish =>
            {
                finish(null, "no connection");
                return () => _cancels++;
            }, (_, e) => error = e);

            _flight.Cancel();

            Assert.That(error, Is.EqualTo("no connection"));
            Assert.That(_cancels, Is.Zero);
            Assert.That(_flight.Running, Is.False);
        }

        [Test]
        public void NullArgumentsAreRejected()
        {
            Assert.Throws<ArgumentNullException>(() => _flight.Join(null, (_, _) => { }));
            Assert.Throws<ArgumentNullException>(() => _flight.Join(Start, null));
        }

        // 定数配列を直接渡すと CA1861 になるので params で受ける
        private static string[] Names(params string[] names) => names;
    }
}

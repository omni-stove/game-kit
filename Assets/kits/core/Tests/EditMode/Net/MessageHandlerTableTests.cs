using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Net.Tests
{
    public sealed class MessageHandlerTableTests
    {
        private static readonly ConnectionId _from = new ConnectionId(7);
        private static readonly string[] _onlyA = { "a:20@#7" };
        private static readonly string[] _everyAndOne = { "every1:20@#7", "one:20@#7", "every2:20@#7", "every1:21@#7", "every2:21@#7" };
        private static readonly string[] _aAB = { "a:20@#7", "a:20@#7", "b:20@#7" };

        [Test]
        public void AMessageGoesToTheHandlersOfItsIdOnly()
        {
            var calls = new List<string>();
            var table = new MessageHandlerTable();
            table.Add(20, new Recording("a", calls));
            table.Add(21, new Recording("b", calls));

            var handled = table.Dispatch(_from, new TestMessage(20));

            Assert.That(handled, Is.True);
            Assert.That(calls, Is.EqualTo(_onlyA));
        }

        [Test]
        public void AnIdWithoutAHandlerIsLeftToTheCaller()
        {
            var calls = new List<string>();
            var table = new MessageHandlerTable();
            table.Add(20, new Recording("a", calls));

            Assert.That(table.Dispatch(_from, new TestMessage(60000)), Is.False);
            Assert.That(table.Handles(60000), Is.False);
            Assert.That(table.Handles(20), Is.True);
            Assert.That(calls, Is.Empty);
        }

        [Test]
        public void HandlersAreCalledInTheOrderTheyWereAddedWhetherForOneIdOrEveryId()
        {
            var calls = new List<string>();
            var table = new MessageHandlerTable();
            table.AddForEveryId(new Recording("every1", calls));
            table.Add(20, new Recording("one", calls));
            table.AddForEveryId(new Recording("every2", calls));

            table.Dispatch(_from, new TestMessage(20));
            table.Dispatch(_from, new TestMessage(21));

            Assert.That(calls, Is.EqualTo(_everyAndOne));
            Assert.That(table.Count, Is.EqualTo(3));
        }

        [Test]
        public void AHandlerAddedAfterAMessageWasDispatchedGetsTheNextOne()
        {
            var calls = new List<string>();
            var table = new MessageHandlerTable();
            table.Add(20, new Recording("a", calls));
            table.Dispatch(_from, new TestMessage(20));

            table.Add(20, new Recording("b", calls));
            table.Dispatch(_from, new TestMessage(20));

            Assert.That(calls, Is.EqualTo(_aAB));
        }

        [Test]
        public void ATypedHandlerReceivesTheMessageAsItsType()
        {
            TestMessage got = null;
            var gotFrom = ConnectionId.None;
            var table = new MessageHandlerTable();
            table.Add<TestMessage>(20, (connection, message) =>
            {
                gotFrom = connection;
                got = message;
            });
            var sent = new TestMessage(20) { Value = 5 };

            table.Dispatch(_from, sent);

            Assert.That(got, Is.SameAs(sent));
            Assert.That(gotFrom, Is.EqualTo(_from));
        }

        [Test]
        public void ATypedHandlerGivenAnotherTypeUnderItsIdThrows()
        {
            var table = new MessageHandlerTable();
            table.Add<TestMessage>(20, (_, __) => { });

            var error = Assert.Throws<InvalidOperationException>(() => table.Dispatch(_from, new OtherTestMessage(20)));

            Assert.That(error.Message, Is.EqualTo("message id 20 is a OtherTestMessage, not the TestMessage its handler takes"));
        }

        [Test]
        public void TheSameHandlerCannotBeAddedTwiceForTheSameMessage()
        {
            var handler = new Recording("a", new List<string>());
            var table = new MessageHandlerTable();
            table.Add(20, handler);

            Assert.Throws<ArgumentException>(() => table.Add(20, handler));
            Assert.Throws<ArgumentException>(() => table.AddForEveryId(handler));
            Assert.DoesNotThrow(() => table.Add(21, handler), "the same handler may take a different id");

            var every = new Recording("every", new List<string>());
            table.AddForEveryId(every);
            Assert.Throws<ArgumentException>(() => table.Add(22, every));
            Assert.That(table.Count, Is.EqualTo(3));
        }

        [Test]
        public void NullsAreRejected()
        {
            var table = new MessageHandlerTable();

            Assert.Throws<ArgumentNullException>(() => table.Add(20, (IMessageHandler)null));
            Assert.Throws<ArgumentNullException>(() => table.Add<TestMessage>(20, null));
            Assert.Throws<ArgumentNullException>(() => table.AddForEveryId(null));
            Assert.Throws<ArgumentNullException>(() => table.Dispatch(_from, null));
            Assert.That(table.Count, Is.Zero);
        }

        [Test]
        public void AHandlerThatThrowsStopsTheHandlersAfterIt()
        {
            var calls = new List<string>();
            var table = new MessageHandlerTable();
            table.Add(20, new Recording("a", calls));
            table.Add<TestMessage>(20, (_, __) => throw new InvalidOperationException("broken"));
            table.Add(20, new Recording("c", calls));

            Assert.Throws<InvalidOperationException>(() => table.Dispatch(_from, new TestMessage(20)));
            Assert.That(calls, Is.EqualTo(_onlyA));
        }

        private sealed class Recording : IMessageHandler
        {
            private readonly string _name;
            private readonly List<string> _calls;

            public Recording(string name, List<string> calls)
            {
                _name = name;
                _calls = calls;
            }

            public void Handle(ConnectionId connection, IMessage message)
            {
                _calls.Add(_name + ":" + message.Id + "@" + connection);
            }
        }
    }
}

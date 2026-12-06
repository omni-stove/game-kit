using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameKit.Runtime.Tests
{
    public sealed class GameSignalTests
    {
        [TestCase(null)]
        [TestCase("")]
        public void ASignalNeedsAName(string name)
        {
            Assert.Throws<ArgumentException>(() => new GameSignal<string>(name));
        }

        [Test]
        public void PublishSetsTheValueAndTellsEverySubscriber()
        {
            var signal = new GameSignal<string>("Test");
            var heard = new List<string>();
            signal.Changed += heard.Add;

            signal.Publish("a");
            signal.Publish("a");

            Assert.That(signal.Value, Is.EqualTo("a"));
            Assert.That(signal.HasValue, Is.True);
            Assert.That(heard, Is.EqualTo(new[] { "a", "a" }));
            Assert.That(signal.ToString(), Is.EqualTo("Test=a"));
        }

        [Test]
        public void ClearTellsOnlyWhenThereWasAValue()
        {
            var signal = new GameSignal<string>("Test");
            var heard = new List<string>();
            signal.Changed += heard.Add;

            signal.Clear();
            signal.Publish("a");
            signal.Clear();

            Assert.That(heard, Is.EqualTo(new[] { "a", null }));
            Assert.That(signal.HasValue, Is.False);
            Assert.That(signal.ToString(), Is.EqualTo("Test=(none)"));
        }

        [Test]
        public void ClearIfCurrentLeavesAValueSomeoneElsePublished()
        {
            var signal = new GameSignal<string>("Test");
            signal.Publish("mine");
            signal.Publish("theirs");

            Assert.That(signal.ClearIfCurrent("mine"), Is.False);
            Assert.That(signal.Value, Is.EqualTo("theirs"));
            Assert.That(signal.ClearIfCurrent("theirs"), Is.True);
            Assert.That(signal.HasValue, Is.False);
        }

        [Test]
        public void ResetDropsTheValueAndTheSubscribersWithoutTelling()
        {
            var signal = new GameSignal<string>("Test");
            var heard = new List<string>();
            signal.Changed += heard.Add;
            signal.Publish("a");

            signal.Reset();
            signal.Publish("b");

            Assert.That(heard, Is.EqualTo(new[] { "a" }));
            Assert.That(signal.Value, Is.EqualTo("b"));
        }

        [Test]
        public void ABrokenSubscriberIsLoggedAndTheOthersStillHear()
        {
            var signal = new GameSignal<string>("Broken");
            var heard = new List<string>();
            signal.Changed += _ => throw new InvalidOperationException("broken view");
            signal.Changed += heard.Add;
            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape("[Signals]") + ".*Broken"));
            LogAssert.Expect(LogType.Exception, new Regex("broken view"));

            signal.Publish("a");

            Assert.That(heard, Is.EqualTo(new[] { "a" }));
        }
    }
}

using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class BlackboardTests
    {
        [Test]
        public void EachKindReadsBackWhatWasSet()
        {
            var board = new Blackboard();
            board.SetBool("alert", true);
            board.SetInt("ammo", 12);
            board.SetFloat("range", 4.5f);
            board.SetText("target", "player-2");

            Assert.That(board.Count, Is.EqualTo(4));
            Assert.That(board.GetBool("alert", false), Is.True);
            Assert.That(board.GetInt("ammo", 0), Is.EqualTo(12));
            Assert.That(board.GetFloat("range", 0f), Is.EqualTo(4.5f));
            Assert.That(board.GetText("target", null), Is.EqualTo("player-2"));
            Assert.That(board.GetFloat("ammo", 0f), Is.EqualTo(12f), "an int widens to a float");
        }

        [Test]
        public void AMissingKeyReadsAsTheFallback()
        {
            var board = new Blackboard();

            Assert.That(board.Has("alert"), Is.False);
            Assert.That(board.GetBool("alert", true), Is.True);
            Assert.That(board.GetInt("ammo", 3), Is.EqualTo(3));
            Assert.That(board.GetText("target", "none"), Is.EqualTo("none"));
            Assert.That(board.TryGet("alert", out var value), Is.False);
            Assert.That(value.IsSet, Is.False);
        }

        [Test]
        public void ReadingAKeyAsAnotherKindIsRejectedWithTheKey()
        {
            var board = new Blackboard();
            board.SetFloat("range", 1f);
            board.SetText("target", "a");

            var e = Assert.Throws<InvalidOperationException>(() => board.GetInt("range", 0));
            Assert.That(e.Message, Does.Contain("'range'"));
            Assert.Throws<InvalidOperationException>(() => board.GetBool("target", false));
            Assert.Throws<InvalidOperationException>(() => board.GetFloat("target", 0f));
        }

        [Test]
        public void SettingAKeyAgainReplacesItsKind()
        {
            var board = new Blackboard();
            board.SetInt("x", 1);
            board.SetText("x", "one");

            Assert.That(board.Count, Is.EqualTo(1));
            Assert.That(board.GetText("x", null), Is.EqualTo("one"));
        }

        [Test]
        public void KeysAreCaseSensitive()
        {
            var board = new Blackboard();
            board.SetBool("Alert", true);

            Assert.That(board.Has("alert"), Is.False);
        }

        [Test]
        public void RemoveAndClearDropKeys()
        {
            var board = new Blackboard();
            board.SetBool("a", true);
            board.SetBool("b", true);

            Assert.That(board.Remove("a"), Is.True);
            Assert.That(board.Remove("a"), Is.False);
            Assert.That(board.Keys, Is.EquivalentTo(new List<string> { "b" }));

            board.Clear();
            Assert.That(board.Count, Is.EqualTo(0));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("  ")]
        public void ABlankKeyIsRejected(string key)
        {
            var board = new Blackboard();

            Assert.Catch<ArgumentException>(() => board.SetBool(key, true));
            Assert.Catch<ArgumentException>(() => board.Has(key));
        }

        [Test]
        public void AnUnsetValueAndANullTextAreRejected()
        {
            var board = new Blackboard();

            Assert.Throws<ArgumentException>(() => board.Set("a", default));
            Assert.Throws<ArgumentNullException>(() => board.SetText("a", null));
        }

        [Test]
        public void ValuesAreEqualOnlyWithTheSameKindAndValue()
        {
            var one = BlackboardValue.FromInt(1);
            var text = BlackboardValue.FromText("a");
            var flag = BlackboardValue.FromBool(true);
            Assert.That(BlackboardValue.FromInt(1), Is.EqualTo(one));
            Assert.That(BlackboardValue.FromInt(1), Is.Not.EqualTo(BlackboardValue.FromFloat(1f)));
            Assert.That(BlackboardValue.FromText("a"), Is.EqualTo(text));
            Assert.That(BlackboardValue.FromText("a") == BlackboardValue.FromText("A"), Is.False);
            Assert.That(BlackboardValue.FromBool(true).GetHashCode(), Is.EqualTo(flag.GetHashCode()));
            Assert.That(BlackboardValue.FromFloat(0.5f).ToString(), Is.EqualTo("0.5"));
        }

        [Test]
        public void ArgsRejectDuplicateAndBlankKeys()
        {
            var duplicate = new[]
            {
                new KeyValuePair<string, BlackboardValue>("a", BlackboardValue.FromInt(1)),
                new KeyValuePair<string, BlackboardValue>("a", BlackboardValue.FromInt(2)),
            };
            var blank = new[] { new KeyValuePair<string, BlackboardValue>(" ", BlackboardValue.FromInt(1)) };
            var unset = new[] { new KeyValuePair<string, BlackboardValue>("a", default(BlackboardValue)) };

            Assert.Throws<ArgumentException>(() => _ = new BehaviorArgs(duplicate));
            Assert.Throws<ArgumentException>(() => _ = new BehaviorArgs(blank));
            Assert.Throws<ArgumentException>(() => _ = new BehaviorArgs(unset));
            Assert.That(BehaviorArgs.Empty.Count, Is.EqualTo(0));
        }
    }
}

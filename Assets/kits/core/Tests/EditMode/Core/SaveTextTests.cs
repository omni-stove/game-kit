using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SaveTextTests
    {
        private static readonly string[] _diskGone = { "the save 'slot' could not be read: disk gone" };
        private static readonly string[] _denied = { "the save 'slot' could not be read: denied" };
        private static readonly string[] _badSave = { "bad save" };
        private static readonly string[] _full = { "full" };
        private static readonly string[] _fullThenReadOnly = { "full", "read only" };

        private readonly List<string> _problems = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _problems.Clear();
        }

        [Test]
        public void ReadReturnsTheWrittenText()
        {
            var storage = new Storage();

            Assert.That(SaveText.Write(storage, "slot", "{}", _problems.Add), Is.True);
            Assert.That(SaveText.Read(storage, "slot", _problems.Add), Is.EqualTo("{}"));
            Assert.That(_problems, Is.Empty);
        }

        [Test]
        public void AnEmptySlotIsNullWithoutAProblem()
        {
            Assert.That(SaveText.Read(new Storage(), "slot", _problems.Add), Is.Null);
            Assert.That(SaveText.Read(new Storage(), "slot", text => text, _problems.Add), Is.Null);
            Assert.That(_problems, Is.Empty);
        }

        [Test]
        public void AnIoFailureOnReadIsReportedAndReadsAsNull()
        {
            var storage = new Storage { Failure = new IOException("disk gone") };

            Assert.That(SaveText.Read(storage, "slot", _problems.Add), Is.Null);
            Assert.That(_problems, Is.EqualTo(_diskGone));
        }

        [Test]
        public void ADeniedReadIsReportedAndReadsAsNull()
        {
            var storage = new Storage { Failure = new UnauthorizedAccessException("denied") };

            Assert.That(SaveText.Read(storage, "slot", text => text, _problems.Add), Is.Null);
            Assert.That(_problems, Is.EqualTo(_denied));
        }

        [Test]
        public void ParsedTextIsReturned()
        {
            var storage = new Storage();
            storage.Write("slot", "7");

            var read = SaveText.Read(storage, "slot", text => new Box(int.Parse(text, CultureInfo.InvariantCulture)), _problems.Add);

            Assert.That(read.Value, Is.EqualTo(7));
            Assert.That(_problems, Is.Empty);
        }

        [Test]
        public void TextTheParserRefusesIsReportedAndReadsAsNull()
        {
            var storage = new Storage();
            storage.Write("slot", "not a save");

            var read = SaveText.Read<Box>(storage, "slot", text => throw new FormatException("bad save"), _problems.Add);

            Assert.That(read, Is.Null);
            Assert.That(_problems, Is.EqualTo(_badSave));
        }

        [Test]
        public void OtherParserFailuresAreNotSwallowed()
        {
            var storage = new Storage();
            storage.Write("slot", "x");

            Assert.Throws<InvalidOperationException>(() =>
                SaveText.Read<Box>(storage, "slot", text => throw new InvalidOperationException("bug"), _problems.Add));
        }

        [Test]
        public void AFailedWriteIsReportedAndKeepsTheOldText()
        {
            var storage = new Storage();
            storage.Write("slot", "old");
            storage.Failure = new IOException("full");

            Assert.That(SaveText.Write(storage, "slot", "new", _problems.Add), Is.False);
            Assert.That(_problems, Is.EqualTo(_full));

            storage.Failure = new UnauthorizedAccessException("read only");
            Assert.That(SaveText.Write(storage, "slot", "new", _problems.Add), Is.False);
            Assert.That(_problems, Is.EqualTo(_fullThenReadOnly));

            storage.Failure = null;
            Assert.That(SaveText.Read(storage, "slot", _problems.Add), Is.EqualTo("old"));
        }

        [Test]
        public void MissingArgumentsAreRefused()
        {
            var storage = new Storage();

            Assert.Throws<ArgumentNullException>(() => SaveText.Read(null, "slot", _problems.Add));
            Assert.Throws<ArgumentNullException>(() => SaveText.Read(storage, null, _problems.Add));
            Assert.Throws<ArgumentNullException>(() => SaveText.Read(storage, "slot", null));
            Assert.Throws<ArgumentNullException>(() => SaveText.Read<Box>(storage, "slot", null, _problems.Add));
            Assert.Throws<ArgumentNullException>(() => SaveText.Write(storage, "slot", null, _problems.Add));
            Assert.Throws<ArgumentNullException>(() => SaveText.Write(null, "slot", "{}", _problems.Add));
        }

        private sealed class Box
        {
            public Box(int value)
            {
                Value = value;
            }

            public int Value { get; }
        }

        private sealed class Storage : ISaveStorage
        {
            private readonly Dictionary<string, string> _slots = new Dictionary<string, string>();

            public Exception Failure { get; set; }

            public bool TryRead(string slot, out string text)
            {
                if (Failure != null)
                {
                    throw Failure;
                }

                return _slots.TryGetValue(slot, out text);
            }

            public void Write(string slot, string text)
            {
                if (Failure != null)
                {
                    throw Failure;
                }

                _slots[slot] = text;
            }

            public void Delete(string slot)
            {
                _slots.Remove(slot);
            }
        }
    }
}

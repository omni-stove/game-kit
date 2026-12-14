using System;
using System.Collections.Generic;
using System.IO;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed class LatencySettingsStoreTests
    {
        private MemoryStorage _storage;
        private List<string> _warnings;

        [SetUp]
        public void SetUp()
        {
            _storage = new MemoryStorage();
            _warnings = new List<string>();
        }

        [Test]
        public void TheDefaultSlotIsAFileNameTheFileStorageAccepts()
        {
            Assert.DoesNotThrow(() => FileSaveStorage.ValidateSlot(LatencySettingsStore.DefaultSlot));
            Assert.That(Create().Slot, Is.EqualTo("latency"));
        }

        [Test]
        public void WithoutASaveTheDefaultIsUsed()
        {
            Assert.That(Create().Load(), Is.EqualTo(0.0));
            Assert.That(Create(defaultOffsetMs: 40.0).Load(), Is.EqualTo(40.0));
            Assert.That(_warnings, Is.Empty);
        }

        [Test]
        public void ASavedOffsetIsReadBackTheSame()
        {
            const double offsetMs = 31.234567890123;

            Assert.That(Create().Save(offsetMs), Is.True);

            Assert.That(Create().Load(), Is.EqualTo(offsetMs));
            Assert.That(_warnings, Is.Empty);
        }

        [TestCase(-300.0)]
        [TestCase(-12.5)]
        [TestCase(0.0)]
        [TestCase(300.0)]
        public void OffsetsAcrossTheRangeAreReadBackTheSame(double offsetMs)
        {
            Create().Save(offsetMs);

            Assert.That(Create().Load(), Is.EqualTo(offsetMs));
        }

        [Test]
        public void TheSaveCarriesItsVersion()
        {
            Create().Save(12.5);

            Assert.That(_storage.Slots[LatencySettingsStore.DefaultSlot], Is.EqualTo("{\"version\":1,\"offsetMs\":12.5}"));
        }

        [Test]
        public void AMeasuredResultIsSaved()
        {
            var result = new LatencyCalibrationResult(LatencyCalibrationStatus.Measured, 45.5, 45.5, 8, 8);

            Assert.That(Create().Save(result), Is.True);

            Assert.That(Create().Load(), Is.EqualTo(45.5));
        }

        [Test]
        public void AResultWithTooFewTapsKeepsTheSavedOffset()
        {
            Create().Save(20.0);
            var result = new LatencyCalibrationResult(LatencyCalibrationStatus.TooFewTaps, 0.0, 0.0, 9, 5);

            Assert.That(Create().Save(result), Is.False);

            Assert.That(Create().Load(), Is.EqualTo(20.0));
        }

        [Test]
        public void AFailedWriteWarnsAndKeepsThePreviousSave()
        {
            Create().Save(20.0);
            _storage.FailWrites = true;

            Assert.That(Create().Save(30.0), Is.False);

            _storage.FailWrites = false;
            Assert.That(Create().Load(), Is.EqualTo(20.0));
            Assert.That(_warnings, Has.Count.EqualTo(1));
            Assert.That(_warnings[0], Does.StartWith("[Rhythm] the latency offset could not be saved to 'latency' (disk full)"));
        }

        [Test]
        public void AFailedReadWarnsAndUsesTheDefault()
        {
            _storage.FailReads = true;

            Assert.That(Create(defaultOffsetMs: 10.0).Load(), Is.EqualTo(10.0));
            Assert.That(_warnings, Has.Count.EqualTo(1));
            Assert.That(_warnings[0], Does.Contain("'latency' could not be read"));
        }

        [TestCase("not json")]
        [TestCase("[]")]
        [TestCase("{\"offsetMs\":12}")]
        [TestCase("{\"version\":\"1\",\"offsetMs\":12}")]
        [TestCase("{\"version\":1.5,\"offsetMs\":12}")]
        [TestCase("{\"version\":0,\"offsetMs\":12}")]
        [TestCase("{\"version\":2,\"offsetMs\":12}")]
        [TestCase("{\"version\":1}")]
        [TestCase("{\"version\":1,\"offsetMs\":\"12\"}")]
        [TestCase("{\"version\":1,\"offsetMs\":1e999}")]
        [TestCase("{\"version\":1,\"offsetMs\":{\"ms\":12}}")]
        public void AnUnreadableSaveWarnsUsesTheDefaultAndIsKept(string text)
        {
            _storage.Slots[LatencySettingsStore.DefaultSlot] = text;

            Assert.That(Create(defaultOffsetMs: 5.0).Load(), Is.EqualTo(5.0));
            Assert.That(_warnings, Has.Count.EqualTo(1));
            Assert.That(_warnings[0], Does.StartWith("[Rhythm] the saved latency offset 'latency' could not be read (invalid latency settings: "));
            Assert.That(_storage.Slots[LatencySettingsStore.DefaultSlot], Is.EqualTo(text));
        }

        [Test]
        public void ASaveFromANewerVersionSaysSo()
        {
            Assert.That(
                () => LatencySettingsStore.FromJson("{\"version\":2,\"offsetMs\":12}"),
                Throws.TypeOf<FormatException>().With.Message.Contains("newer version"));
        }

        [Test]
        public void UnknownItemsAreSkipped()
        {
            Assert.That(LatencySettingsStore.FromJson("{\"version\":1,\"device\":\"headphones\",\"offsetMs\":-8.25}"), Is.EqualTo(-8.25));
        }

        [Test]
        public void ASavedOffsetOutsideTheRangeIsClampedWithAWarning()
        {
            _storage.Slots[LatencySettingsStore.DefaultSlot] = "{\"version\":1,\"offsetMs\":250}";
            var narrow = new LatencyCalibrationSpec(minOffsetMs: -100.0, maxOffsetMs: 100.0);

            Assert.That(Create(spec: narrow).Load(), Is.EqualTo(100.0));
            Assert.That(_warnings, Is.EqualTo(new[] { "[Rhythm] the saved latency offset 'latency' is 250ms, outside the allowed range; using 100ms" }));
        }

        [TestCase(301.0)]
        [TestCase(-301.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void SaveRefusesAnOffsetOutsideTheRange(double offsetMs)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Create().Save(offsetMs));
            Assert.That(_storage.Slots, Is.Empty);
        }

        [Test]
        public void TheDefaultMustBeInTheRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Create(defaultOffsetMs: 301.0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Create(defaultOffsetMs: double.NaN));
        }

        [Test]
        public void DeleteGoesBackToTheDefault()
        {
            Create().Save(20.0);

            Create().Delete();

            Assert.That(_storage.Slots, Is.Empty);
            Assert.That(Create().Load(), Is.EqualTo(0.0));
        }

        [Test]
        public void TheSaveIsWrittenAsAFileUnderItsOwnName()
        {
            var root = Path.Combine(Path.GetTempPath(), "LatencySettingsStoreTests-" + Guid.NewGuid().ToString("N"));
            try
            {
                var storage = new FileSaveStorage(root);
                new LatencySettingsStore(storage, warn: _warnings.Add).Save(-17.75);

                Assert.That(File.Exists(Path.Combine(root, "latency.json")), Is.True);
                Assert.That(new LatencySettingsStore(storage, warn: _warnings.Add).Load(), Is.EqualTo(-17.75));
                Assert.That(_warnings, Is.Empty);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        [TestCase("../latency")]
        [TestCase("saves/latency")]
        [TestCase("")]
        public void RefusesASlotTheFileStorageWouldRefuse(string slot)
        {
            Assert.Throws(Is.InstanceOf<ArgumentException>(), () => new LatencySettingsStore(_storage, slot));
        }

        [Test]
        public void NeedsAStorage()
        {
            Assert.Throws<ArgumentNullException>(() => new LatencySettingsStore(null));
            Assert.Throws<ArgumentNullException>(() => LatencySettingsStore.FromJson(null));
        }

        private LatencySettingsStore Create(LatencyCalibrationSpec spec = null, double defaultOffsetMs = 0.0)
        {
            return new LatencySettingsStore(_storage, LatencySettingsStore.DefaultSlot, spec, defaultOffsetMs, _warnings.Add);
        }

        private sealed class MemoryStorage : ISaveStorage
        {
            public Dictionary<string, string> Slots { get; } = new Dictionary<string, string>();

            public bool FailWrites { get; set; }

            public bool FailReads { get; set; }

            public bool TryRead(string slot, out string text)
            {
                if (FailReads)
                {
                    throw new IOException("locked");
                }

                return Slots.TryGetValue(slot, out text);
            }

            public void Write(string slot, string text)
            {
                if (FailWrites)
                {
                    throw new IOException("disk full");
                }

                Slots[slot] = text;
            }

            public void Delete(string slot) => Slots.Remove(slot);
        }
    }
}

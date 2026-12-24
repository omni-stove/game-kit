using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class InputReplayTests
    {
        private const string _kitId = "platformer";
        private const ulong _contentHash = 0x1234_5678_9ABC_DEF0UL;
        private const int _stepsPerSecond = 60;
        private const ulong _seed = 0xC0FFEEUL;
        private const int _padBytes = 6;
        private const int _restartMark = 1;
        private const int _checkpointMark = 7;

        private static readonly DateTime _recordedAt = new DateTime(2026, 12, 24, 10, 30, 15, DateTimeKind.Utc);

        [Test]
        public void WritingAndReadingKeepsInputsMarksAndHeaderToTheBit()
        {
            var recorder = NewRecorder();
            var pads = new[]
            {
                new Pad(0f, false, 0),
                new Pad(-0f, false, 0),
                new Pad(float.Epsilon, true, 1),
                new Pad(BitConverter.Int32BitsToSingle(0x3F80_0001), false, 0),
                new Pad(0.1f, false, 3),
                new Pad(0.1f, false, 3),
                new Pad(-1f, true, 255),
            };

            recorder.Mark(_checkpointMark);
            for (var i = 0; i < pads.Length; i++)
            {
                if (i == 3)
                {
                    recorder.Mark(_restartMark);
                    recorder.Mark(-5);
                }

                recorder.Record(pads[i]);
            }

            recorder.Mark(_checkpointMark);
            var written = recorder.Finish(0xFEED_FACE_CAFE_BEEFUL);

            var read = InputReplayFile.Read(new MemoryStream(InputReplayFile.ToBytes(written)));

            Assert.That(read.Header.KitId, Is.EqualTo(_kitId));
            Assert.That(read.Header.ContentHash, Is.EqualTo(_contentHash));
            Assert.That(read.Header.StepsPerSecond, Is.EqualTo(_stepsPerSecond));
            Assert.That(read.Header.Seed, Is.EqualTo(_seed));
            Assert.That(read.Header.RecordedAtUtc, Is.EqualTo(_recordedAt));
            Assert.That(read.Header.RecordedAtUtc.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(read.Header.StepCount, Is.EqualTo(7));
            Assert.That(read.Header.FinalStateHash, Is.EqualTo(0xFEED_FACE_CAFE_BEEFUL));
            Assert.That(read.InputBytes, Is.EqualTo(_padBytes));
            Assert.That(read.Runs.Count, Is.EqualTo(6), "the two 0.1f pads share a run; 0f and -0f do not");
            Assert.That(read.Marks, Is.EqualTo(new[]
            {
                new InputReplayMark(0, _checkpointMark),
                new InputReplayMark(3, _restartMark),
                new InputReplayMark(3, -5),
                new InputReplayMark(7, _checkpointMark),
            }));

            var player = new InputReplayPlayer<Pad>(read, Pad.Decode);
            for (var i = 0; i < pads.Length; i++)
            {
                Assert.That(read.InputAt(i).ToArray(), Is.EqualTo(written.InputAt(i).ToArray()), "step " + i);
                while (player.TryTakeMark(out _))
                {
                }

                Assert.That(player.TryNext(out var pad), Is.True);
                Assert.That(BitConverter.SingleToInt32Bits(pad.Move), Is.EqualTo(BitConverter.SingleToInt32Bits(pads[i].Move)), "step " + i);
                Assert.That(pad.Jump, Is.EqualTo(pads[i].Jump), "step " + i);
                Assert.That(pad.Presses, Is.EqualTo(pads[i].Presses), "step " + i);
            }

            Assert.That(player.TryTakeMark(out var last), Is.True);
            Assert.That(last, Is.EqualTo(_checkpointMark));
            Assert.That(player.TryNext(out _), Is.False);
            Assert.That(player.IsEnded, Is.True);
        }

        [Test]
        public void SkippingMarksStillEndsThePlayer()
        {
            var recorder = NewRecorder();
            recorder.Mark(_restartMark);
            recorder.Record(new Pad(1f, false, 0));
            recorder.Record(new Pad(0.5f, false, 0));
            recorder.Mark(_checkpointMark);
            var read = InputReplayFile.Read(new MemoryStream(InputReplayFile.ToBytes(recorder.Finish(1UL))));
            var player = new InputReplayPlayer<Pad>(read, Pad.Decode);

            while (!player.IsEnded)
            {
                player.TryNext(out _);
            }

            Assert.That(player.Step, Is.EqualTo(2));
            Assert.That(player.TryTakeMark(out _), Is.False);
        }

        [Test]
        public void TheSaveTextComesBackAsTheSameBytes()
        {
            var replay = RecordRun(40);

            var text = InputReplayFile.ToText(replay);

            Assert.That(InputReplayFile.ToBytes(InputReplayFile.FromText(text)), Is.EqualTo(InputReplayFile.ToBytes(replay)));
        }

        [Test]
        public void PlayingTheRecordingBackEndsInTheRecordedStateHash()
        {
            var recorded = new Sim(_seed);
            var recorder = NewRecorder();
            var clock = new FrameClock<Pad>(
                _stepsPerSecond,
                5,
                (pad, presses) => new Pad(pad.Move, pad.Jump, presses),
                () => true,
                pad =>
                {
                    recorder.Record(pad);
                    recorded.Step(pad);
                });

            for (var frame = 0; frame < 240; frame++)
            {
                if (frame == 120)
                {
                    recorder.Mark(_restartMark);
                    recorded.Restart();
                }

                var move = (float)Math.Sin(frame * 0.07) * 0.8f;
                var frameSeconds = frame % 3 == 0 ? 1.0 / 30.0 : 1.0 / 60.0;
                clock.Advance(new Pad(move, frame % 40 < 4, 0), frame % 17 == 0 ? 1 : 0, frameSeconds);
            }

            var replay = InputReplayFile.Read(new MemoryStream(InputReplayFile.ToBytes(recorder.Finish(recorded.Hash()))));
            Assert.That(replay.StepCount, Is.GreaterThan(240), "frames of 1/30 s run two steps");

            var played = Play(replay, true);
            Assert.That(played, Is.EqualTo(replay.Header.FinalStateHash));

            var withoutMarks = Play(replay, false);
            Assert.That(withoutMarks, Is.Not.EqualTo(replay.Header.FinalStateHash), "the restart mark changes the run, so skipping it must show");
        }

        [Test]
        public void StepsTheClockDropsAreNotRecorded()
        {
            var recorder = NewRecorder();
            var running = true;
            var clock = new FrameClock<Pad>(_stepsPerSecond, 5, (pad, _) => pad, () => running, recorder.Record);

            clock.Advance(new Pad(1f, false, 0), 0, 3.0 / _stepsPerSecond);
            running = false;
            clock.Advance(new Pad(1f, false, 0), 0, 3.0 / _stepsPerSecond);

            Assert.That(recorder.StepCount, Is.EqualTo(3));
        }

        [Test]
        public void ATruncatedFileIsRefusedAtEveryLength()
        {
            var bytes = InputReplayFile.ToBytes(RecordRun(30));

            for (var length = 0; length < bytes.Length; length++)
            {
                var cut = new byte[length];
                Array.Copy(bytes, cut, length);
                Assert.Throws<InvalidDataException>(() => InputReplayFile.Read(new MemoryStream(cut)), "cut to " + length + " bytes");
            }
        }

        [Test]
        public void ExtraBytesAfterTheLastMarkAreRefused()
        {
            var bytes = InputReplayFile.ToBytes(RecordRun(30));
            var longer = new byte[bytes.Length + 1];
            bytes.CopyTo(longer, 0);

            Assert.Throws<InvalidDataException>(() => InputReplayFile.Read(new MemoryStream(longer)));
        }

        [Test]
        public void AnotherMarkIsRefused()
        {
            var bytes = InputReplayFile.ToBytes(RecordRun(30));
            bytes[2] = (byte)'R';

            var e = Assert.Throws<InvalidDataException>(() => InputReplayFile.Read(new MemoryStream(bytes)));
            Assert.That(e.Message, Does.Contain("SKIR"));
        }

        [Test]
        public void ANetworkReplayIsNotReadAsAnInputReplay()
        {
            var network = new MemoryStream();
            using (new ReplayWriter(network, new ReplayHeader(1, "1.0", "Harbor", _recordedAt, 30, 1), true))
            {
            }

            Assert.Throws<InvalidDataException>(() => InputReplayFile.Read(new MemoryStream(network.ToArray())));
        }

        [Test]
        public void AnotherFormatVersionIsRefused()
        {
            var bytes = InputReplayFile.ToBytes(RecordRun(30));
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4), InputReplayFile.FormatVersion + 1);

            var e = Assert.Throws<InvalidDataException>(() => InputReplayFile.Read(new MemoryStream(bytes)));
            Assert.That(e.Message, Does.Contain("format 2"));
        }

        [Test]
        public void RunsThatDoNotAddUpToTheStepCountAreRefused()
        {
            var bytes = InputReplayFile.ToBytes(RecordRun(30));
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(36), 31);

            Assert.Throws<InvalidDataException>(() => InputReplayFile.Read(new MemoryStream(bytes)));
        }

        [Test]
        public void AnotherContentHashKitOrStepRateIsRefusedWithItsReason()
        {
            var replay = InputReplayFile.Read(new MemoryStream(InputReplayFile.ToBytes(RecordRun(30))));

            Assert.That(replay.Check(_kitId, _contentHash, _stepsPerSecond), Is.EqualTo(InputReplayVerdict.Playable));
            Assert.That(replay.Check(_kitId, _contentHash + 1, _stepsPerSecond), Is.EqualTo(InputReplayVerdict.OtherContent));
            Assert.That(replay.Check("shmup", _contentHash, _stepsPerSecond), Is.EqualTo(InputReplayVerdict.OtherKit));
            Assert.That(replay.Check(_kitId, _contentHash, 50), Is.EqualTo(InputReplayVerdict.OtherStepRate));
        }

        [Test]
        public void ALongRunOfTheSameInputDoesNotGrowWithTheStepCount()
        {
            var shortRun = InputReplayFile.ToBytes(RecordHeld(10));
            var longRun = InputReplayFile.ToBytes(RecordHeld(100000));

            Assert.That(longRun.Length, Is.EqualTo(shortRun.Length));
        }

        [Test]
        public void TheRecorderRefusesToRecordAfterItFinishes()
        {
            var recorder = NewRecorder();
            recorder.Record(new Pad(0f, false, 0));
            recorder.Finish(0);

            Assert.Throws<InvalidOperationException>(() => recorder.Record(new Pad(0f, false, 0)));
            Assert.Throws<InvalidOperationException>(() => recorder.Mark(_restartMark));
            Assert.Throws<InvalidOperationException>(() => recorder.Finish(0));
        }

        [Test]
        public void TheHeaderRefusesALocalTimeAndAnEmptyKit()
        {
            Assert.Throws<ArgumentException>(() => new InputReplayHeader(_kitId, 0, 60, 0, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local)));
            Assert.Throws<ArgumentException>(() => new InputReplayHeader(string.Empty, 0, 60, 0, _recordedAt));
            Assert.Throws<ArgumentOutOfRangeException>(() => new InputReplayHeader(_kitId, 0, 0, 0, _recordedAt));
        }

        [Test]
        public void StateHashMixesInOrderWithHashRandomMix()
        {
            var hash = StateHash.Empty.Add(1).Add(2UL);

            Assert.That(hash.Value, Is.EqualTo(HashRandom.Mix(HashRandom.Mix(1UL) ^ 2UL)));
            Assert.That(StateHash.Empty.Add(2).Add(1), Is.Not.EqualTo(hash));
        }

        [Test]
        public void StateHashKeepsFloatBitsAndTellsNullFromEmptyText()
        {
            Assert.That(StateHash.Empty.Add(0f), Is.Not.EqualTo(StateHash.Empty.Add(-0f)));
            var tenth = 0.1f;
            Assert.That(StateHash.Empty.Add(tenth), Is.EqualTo(StateHash.Empty.Add(0.1f)));
            Assert.That(StateHash.Empty.Add((string)null), Is.Not.EqualTo(StateHash.Empty.Add(string.Empty)));
            Assert.That(StateHash.Empty.Add("{\"speed\":1}"), Is.Not.EqualTo(StateHash.Empty.Add("{\"speed\":2}")));
            Assert.That(StateHash.Empty.Add("abcde"), Is.Not.EqualTo(StateHash.Empty.Add("abcd").Add("e")));
        }

        [Test]
        public void TheStoreKeepsOnlyTheNewestReplays()
        {
            var storage = new Storage();
            var store = new InputReplayStore(storage, "platformer-replay", new ReplaySpec(maxReplays: 2).MaxReplays);

            var first = store.Save(RecordRun(5, _recordedAt));
            var second = store.Save(RecordRun(5, _recordedAt));
            var third = store.Save(RecordRun(5, _recordedAt.AddMinutes(1)));

            Assert.That(first, Is.EqualTo("20261224-103015"));
            Assert.That(second, Is.EqualTo("20261224-103015-2"), "a replay in the same second does not overwrite the other");
            Assert.That(third, Is.EqualTo("20261224-103115"));
            Assert.That(store.Ids(), Is.EqualTo(new[] { second, third }));
            Assert.That(storage.Slots.ContainsKey(store.SlotFor(first)), Is.False);
            Assert.That(store.Read(first, _kitId, _contentHash, _stepsPerSecond).Status, Is.EqualTo(InputReplayReadStatus.Missing));
        }

        [Test]
        public void TheStoreReadsBackWhatItSavedAndRefusesOtherContent()
        {
            var storage = new Storage();
            var store = new InputReplayStore(storage, "platformer-replay");
            var replay = RecordRun(12);
            var id = store.Save(replay);

            var found = store.Read(id, _kitId, _contentHash, _stepsPerSecond);
            Assert.That(found.Status, Is.EqualTo(InputReplayReadStatus.Found));
            Assert.That(InputReplayFile.ToBytes(found.Replay), Is.EqualTo(InputReplayFile.ToBytes(replay)));

            var other = store.Read(id, _kitId, _contentHash ^ 1, _stepsPerSecond);
            Assert.That(other.Status, Is.EqualTo(InputReplayReadStatus.OtherContent));
            Assert.That(other.Replay, Is.Null);
            Assert.That(store.Read(id, "shmup", _contentHash, _stepsPerSecond).Status, Is.EqualTo(InputReplayReadStatus.OtherKit));
            Assert.That(store.Read(id, _kitId, _contentHash, 30).Status, Is.EqualTo(InputReplayReadStatus.OtherStepRate));
        }

        [Test]
        public void TheStoreReportsABrokenReplayAsCorrupt()
        {
            var storage = new Storage();
            var store = new InputReplayStore(storage, "platformer-replay");
            var id = store.Save(RecordRun(12));

            storage.Slots[store.SlotFor(id)] = "not base64!";
            Assert.That(store.Read(id, _kitId, _contentHash, _stepsPerSecond).Status, Is.EqualTo(InputReplayReadStatus.Corrupt));

            storage.Slots[store.SlotFor(id)] = Convert.ToBase64String(new byte[] { (byte)'S', (byte)'K', (byte)'I' });
            var cut = store.Read(id, _kitId, _contentHash, _stepsPerSecond);
            Assert.That(cut.Status, Is.EqualTo(InputReplayReadStatus.Corrupt));
            Assert.That(cut.Problem, Is.Not.Empty);
        }

        [Test]
        public void TheStoreDeletesFromTheIndexAndTheSlot()
        {
            var storage = new Storage();
            var store = new InputReplayStore(storage, "platformer-replay");
            var id = store.Save(RecordRun(3));

            Assert.That(store.Delete(id), Is.True);
            Assert.That(store.Ids(), Is.Empty);
            Assert.That(storage.Slots.ContainsKey(store.SlotFor(id)), Is.False);
            Assert.That(store.Delete(id), Is.False);
        }

        private static InputReplayRecorder<Pad> NewRecorder(DateTime? recordedAt = null)
        {
            return new InputReplayRecorder<Pad>(
                new InputReplayHeader(_kitId, _contentHash, _stepsPerSecond, _seed, recordedAt ?? _recordedAt), _padBytes, Pad.Encode);
        }

        private static InputReplay RecordRun(int steps, DateTime? recordedAt = null)
        {
            var recorder = NewRecorder(recordedAt);
            for (var i = 0; i < steps; i++)
            {
                if (i == steps / 2)
                {
                    recorder.Mark(_restartMark);
                }

                recorder.Record(new Pad(i * 0.25f, i % 4 == 0, i % 3));
            }

            return recorder.Finish((ulong)steps);
        }

        private static InputReplay RecordHeld(int steps)
        {
            var recorder = NewRecorder();
            for (var i = 0; i < steps; i++)
            {
                recorder.Record(new Pad(0.5f, true, 0));
            }

            return recorder.Finish(0);
        }

        private static ulong Play(InputReplay replay, bool takeMarks)
        {
            var sim = new Sim(replay.Header.Seed);
            var player = new InputReplayPlayer<Pad>(replay, Pad.Decode);
            while (!player.IsEnded)
            {
                while (takeMarks && player.TryTakeMark(out var id))
                {
                    if (id == _restartMark)
                    {
                        sim.Restart();
                    }
                }

                if (player.TryNext(out var pad))
                {
                    sim.Step(pad);
                }
                else if (!takeMarks)
                {
                    break;
                }
            }

            return sim.Hash();
        }

        private readonly struct Pad
        {
            public Pad(float move, bool jump, int presses)
            {
                Move = move;
                Jump = jump;
                Presses = presses;
            }

            public float Move { get; }

            public bool Jump { get; }

            public int Presses { get; }

            public static void Encode(Pad pad, Span<byte> bytes)
            {
                InputReplayBytes.WriteSingle(bytes, pad.Move);
                bytes[4] = pad.Jump ? (byte)1 : (byte)0;
                bytes[5] = (byte)pad.Presses;
            }

            public static Pad Decode(ReadOnlySpan<byte> bytes)
            {
                return new Pad(InputReplayBytes.ReadSingle(bytes), bytes[4] != 0, bytes[5]);
            }
        }

        // 小さな決定的な進行。乱数の種から揺れを足すので、種と入力のどちらがずれても終わりの状態が変わる。
        private sealed class Sim
        {
            private ulong _random;
            private float _x;
            private float _y;
            private float _vy;
            private int _jumps;
            private int _presses;

            public Sim(ulong seed)
            {
                _random = seed;
            }

            public void Step(Pad pad)
            {
                _x += pad.Move * 0.125f + (float)(HashRandom.Unit(HashRandom.Next(ref _random)) * 0.001);
                if (pad.Jump && _y <= 0f)
                {
                    _vy = 0.3f;
                    _jumps++;
                }

                _vy -= 0.02f;
                _y = Math.Max(0f, _y + _vy);
                if (_y <= 0f)
                {
                    _vy = 0f;
                }

                _presses += pad.Presses;
            }

            public void Restart()
            {
                _x = 0f;
                _y = 0f;
                _vy = 0f;
            }

            public ulong Hash()
            {
                return StateHash.Empty.Add(_x).Add(_y).Add(_vy).Add(_jumps).Add(_presses).Add(_random).Value;
            }
        }

        private sealed class Storage : ISaveStorage
        {
            public readonly Dictionary<string, string> Slots = new Dictionary<string, string>(StringComparer.Ordinal);

            public bool TryRead(string slot, out string text)
            {
                return Slots.TryGetValue(slot, out text);
            }

            public void Write(string slot, string text)
            {
                Slots[slot] = text;
            }

            public void Delete(string slot)
            {
                Slots.Remove(slot);
            }
        }
    }
}

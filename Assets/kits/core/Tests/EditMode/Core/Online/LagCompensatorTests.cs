using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class LagCompensatorTests
    {
        // float は 2^24 より上の奇数も小数部も表せないので、そこを越えた奇数の tick で確かめる。
        private const int _lateTick = (1 << 24) + 1;

        [Test]
        public void DefaultsTo64TicksOfHistoryAnd12TicksOfRewind()
        {
            var compensator = Create();

            Assert.That(compensator.HistoryCapacity, Is.EqualTo(64));
            Assert.That(compensator.MaxRewindTicks, Is.EqualTo(12));
            Assert.That(LagCompensator<string>.DefaultMaxRewindTicks, Is.EqualTo(12));
        }

        [Test]
        public void RejectsInvalidSettings()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Create(historyCapacity: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Create(maxRewindTicks: -1));
            Assert.Throws<ArgumentNullException>(() => new LagCompensator<string>(null));
        }

        [Test]
        public void RewindReturnsOnlyEntitiesWithPositionAtTick()
        {
            var compensator = Create();
            compensator.Record(10, 1, new Vector3(0, 0, 0));
            compensator.Record(11, 1, new Vector3(2, 0, 0));
            compensator.Record(11, 2, new Vector3(9, 9, 9));

            var positions = compensator.Rewind(10.5f);

            Assert.That(positions, Has.Count.EqualTo(1));
            Assert.That(positions[1], Is.EqualTo(new Vector3(1, 0, 0)));
        }

        [Test]
        public void RewindInterpolatesAcrossSkippedTicks()
        {
            var compensator = Create();
            compensator.Record(0, 7, Vector3.Zero);
            compensator.Record(3, 7, new Vector3(0, 0, 6));

            var positions = compensator.Rewind(2f);

            Assert.That(positions[7], Is.EqualTo(new Vector3(0, 0, 4)));
        }

        [Test]
        public void RemoveDropsEntity()
        {
            var compensator = Create();
            compensator.Record(1, 1, Vector3.Zero);
            compensator.Record(1, 2, Vector3.One);

            Assert.That(compensator.Remove(1), Is.True);
            Assert.That(compensator.Remove(1), Is.False);

            var positions = compensator.Rewind(1f);
            Assert.That(positions.ContainsKey(1), Is.False);
            Assert.That(positions[2], Is.EqualTo(Vector3.One));
        }

        [Test]
        public void RemovedEntityStartsFreshHistory()
        {
            var compensator = Create();
            compensator.Record(5, 1, Vector3.Zero);
            compensator.Remove(1);

            compensator.Record(2, 1, Vector3.One);

            Assert.That(compensator.Rewind(5f).ContainsKey(1), Is.False);
            Assert.That(compensator.Rewind(2f)[1], Is.EqualTo(Vector3.One));
        }

        [Test]
        public void RewindClampsToMaxRewindTicks()
        {
            var compensator = Create(maxRewindTicks: 12);
            for (var tick = 0; tick <= 30; tick++)
            {
                compensator.Record(tick, 1, new Vector3(tick, 0, 0));
            }

            Assert.That(compensator.Rewind(5f, 30)[1], Is.EqualTo(new Vector3(18, 0, 0)));
            Assert.That(compensator.Rewind(18f, 30)[1], Is.EqualTo(new Vector3(18, 0, 0)));
            Assert.That(compensator.Rewind(20.5f, 30)[1], Is.EqualTo(new Vector3(20.5f, 0, 0)));
        }

        [Test]
        public void RewindClampsFutureTickToCurrentTick()
        {
            var compensator = Create();
            compensator.Record(10, 1, Vector3.One);

            Assert.That(compensator.Rewind(11f, 10)[1], Is.EqualTo(Vector3.One));
        }

        [Test]
        public void ClampTick()
        {
            var compensator = Create(maxRewindTicks: 4);

            Assert.That(compensator.ClampTick(1f, 10), Is.EqualTo(6f));
            Assert.That(compensator.ClampTick(7.5f, 10), Is.EqualTo(7.5f));
            Assert.That(compensator.ClampTick(12f, 10), Is.EqualTo(10f));
            Assert.That(compensator.ClampTick(float.NaN, 10), Is.NaN);
        }

        [Test]
        public void RewindStanceReturnsWhatTheGamesHistorySamples()
        {
            var compensator = Create();
            compensator.Record(10, 1, Vector3.Zero, "stand");
            compensator.Record(11, 1, Vector3.UnitX, "prone");
            compensator.Record(11, 2, Vector3.UnitZ, "crouch");

            var at = compensator.RewindStance(10.5f);

            Assert.That(compensator.Rewind(10.5f)[1], Is.EqualTo(new Vector3(0.5f, 0, 0)));
            Assert.That(at, Has.Count.EqualTo(1));
            Assert.That(at[1], Is.EqualTo("stand"));
            Assert.That(compensator.RewindStance(11f)[1], Is.EqualTo("prone"));
            Assert.That(compensator.RewindStance(11f)[2], Is.EqualTo("crouch"));
        }

        [Test]
        public void EachEntityGetsItsOwnStanceHistoryWithTheHistoryCapacity()
        {
            var made = new List<int>();
            var compensator = new LagCompensator<string>(
                capacity =>
                {
                    made.Add(capacity);
                    return new StepHistory();
                },
                historyCapacity: 8);

            compensator.Record(1, 1, Vector3.Zero, "a");
            compensator.Record(2, 1, Vector3.Zero, "b");
            compensator.Record(2, 2, Vector3.Zero, "c");

            Assert.That(made, Is.EqualTo(Values(8, 8)));
        }

        [Test]
        public void AFactoryThatReturnsNullIsRefusedWhenTheStanceIsRecorded()
        {
            var compensator = new LagCompensator<string>(_ => null);

            Assert.Throws<InvalidOperationException>(() => compensator.Record(1, 1, Vector3.Zero, "a"));
        }

        [Test]
        public void PositionOnlyRecordsHaveNoStance()
        {
            var compensator = Create();
            compensator.Record(10, 1, Vector3.Zero);

            Assert.That(compensator.Rewind(10f), Has.Count.EqualTo(1));
            Assert.That(compensator.RewindStance(10f), Is.Empty);
        }

        [Test]
        public void RemoveDropsStanceHistoryToo()
        {
            var compensator = Create();
            compensator.Record(10, 1, Vector3.Zero, "crouch");

            Assert.That(compensator.Remove(1), Is.True);
            Assert.That(compensator.Rewind(10f), Is.Empty);
            Assert.That(compensator.RewindStance(10f), Is.Empty);
            Assert.That(compensator.Remove(1), Is.False);
        }

        [Test]
        public void StanceIsNotRecordedWhenThePositionTickIsRejected()
        {
            var compensator = Create();
            compensator.Record(10, 1, Vector3.Zero, "stand");

            Assert.Throws<ArgumentOutOfRangeException>(() => compensator.Record(9, 1, Vector3.Zero, "crouch"));
            Assert.That(compensator.RewindStance(10f)[1], Is.EqualTo("stand"));
        }

        [Test]
        public void TheLeanIsRewoundWithThePositionAndInterpolated()
        {
            var compensator = Create();
            compensator.Record(10, 1, Vector3.Zero, "stand", Vector3.Zero);
            compensator.Record(11, 1, Vector3.Zero, "stand", new Vector3(0.4f, 0f, 0f));
            compensator.Record(11, 2, Vector3.One, "crouch");

            var lean = compensator.RewindLean(10.5f);
            Assert.That(lean, Has.Count.EqualTo(1));
            Assert.That(lean[1], Is.EqualTo(new Vector3(0.2f, 0f, 0f)));
            Assert.That(compensator.RewindLean(11f)[1], Is.EqualTo(new Vector3(0.4f, 0f, 0f)));
            Assert.That(compensator.RewindLean(11f)[2], Is.EqualTo(Vector3.Zero), "a record without a lean is upright");
            Assert.That(compensator.RewindStance(11f)[2], Is.EqualTo("crouch"));
        }

        [Test]
        public void RemoveDropsTheLeanToo()
        {
            var compensator = Create();
            compensator.Record(10, 1, Vector3.Zero, "stand", Vector3.UnitX);

            Assert.That(compensator.Remove(1), Is.True);
            Assert.That(compensator.RewindLean(10f), Is.Empty);
        }

        [Test]
        public void RewindInterpolatesBetweenTicksPastTheFloatRange()
        {
            var compensator = Create();
            compensator.Record(_lateTick, 1, Vector3.Zero, "stand", Vector3.Zero);
            compensator.Record(_lateTick + 1, 1, new Vector3(4f, 0f, 0f), "crouch", new Vector3(0.4f, 0f, 0f));

            var clamped = compensator.ClampTick(_lateTick + 0.25d, _lateTick + 1);

            Assert.That(clamped, Is.EqualTo(16777217.25d));
            Assert.That(compensator.Rewind(clamped)[1], Is.EqualTo(new Vector3(1f, 0f, 0f)));
            Assert.That(compensator.Rewind(_lateTick + 0.25d, _lateTick + 1)[1], Is.EqualTo(new Vector3(1f, 0f, 0f)));
            Assert.That(compensator.RewindLean(clamped)[1], Is.EqualTo(new Vector3(0.1f, 0f, 0f)));
            Assert.That(compensator.RewindStance(clamped)[1], Is.EqualTo("stand"), "the stance history gets the double tick");
        }

        [Test]
        public void ClampTickKeepsOddTicksPastTheFloatRange()
        {
            var compensator = Create(maxRewindTicks: 4);

            Assert.That(compensator.ClampTick(0d, _lateTick + 4), Is.EqualTo(16777217d));
            Assert.That(compensator.ClampTick(_lateTick + 2.5d, _lateTick + 4), Is.EqualTo(16777219.5d));
            Assert.That(compensator.ClampTick(_lateTick + 9d, _lateTick + 4), Is.EqualTo(16777221d));
        }

        private static LagCompensator<string> Create(
            int historyCapacity = HitboxHistory.DefaultCapacity, int maxRewindTicks = LagCompensator<string>.DefaultMaxRewindTicks)
        {
            return new LagCompensator<string>(_ => new StepHistory(), historyCapacity, maxRewindTicks);
        }

        // 定数配列を直接渡すと CA1861 になるので params で受ける
        private static int[] Values(params int[] values) => values;

        private sealed class StepHistory : IStanceHistory<string>
        {
            private readonly List<KeyValuePair<int, string>> _records = new List<KeyValuePair<int, string>>();

            public void Record(int tick, string stance)
            {
                if (_records.Count > 0 && _records[_records.Count - 1].Key == tick)
                {
                    _records[_records.Count - 1] = new KeyValuePair<int, string>(tick, stance);
                    return;
                }

                _records.Add(new KeyValuePair<int, string>(tick, stance));
            }

            public bool TrySample(double tick, out string stance)
            {
                stance = null;
                if (_records.Count == 0 || tick < _records[0].Key || tick > _records[_records.Count - 1].Key)
                {
                    return false;
                }

                foreach (var record in _records)
                {
                    if (record.Key <= tick)
                    {
                        stance = record.Value;
                    }
                }

                return true;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SoundModelTests
    {
        private static readonly string[] _twoClips = { "hit.a", "hit.b" };
        private static readonly string[] _threeClips = { "step.a", "step.b", "step.c" };
        private static readonly string[] _oneClipGone = { "hit.a", "hit.gone" };
        private static readonly string[] _everyClipGone = { "nowhere" };

        private FakeClips _clips;
        private Queue<double> _rolls;

        [SetUp]
        public void SetUp()
        {
            _clips = new FakeClips();
            _clips.Add("hit.a", 1f);
            _clips.Add("hit.b", 1f);
            _clips.Add("step.a", 0.5f);
            _clips.Add("step.b", 0.5f);
            _clips.Add("step.c", 0.5f);
            _clips.Add("coin", 2f);
            _clips.Add("alarm", 4f);
            _rolls = new Queue<double>();
        }

        [Test]
        public void TwoClipsTakeTurns()
        {
            var model = Model(new SoundSpec(sounds: new[] { new SoundEntry("hit", _twoClips) }));
            Roll(0.9, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0);

            var first = model.Play("hit", 0.0, _clips);
            var second = model.Play("hit", 0.1, _clips);
            var third = model.Play("hit", 0.2, _clips);

            Assert.That(first.ClipId, Is.EqualTo("hit.b"));
            Assert.That(second.ClipId, Is.EqualTo("hit.a"), "the clip played last is not picked again");
            Assert.That(third.ClipId, Is.EqualTo("hit.b"));
        }

        [Test]
        public void ThreeClipsNeverRepeatTheLastOne()
        {
            var model = new SoundModel(new SoundSpec(sounds: new[] { new SoundEntry("step", _threeClips) }), 7UL);

            var previous = model.Play("step", 0.0, _clips).ClipId;
            for (var i = 1; i < 50; i++)
            {
                var next = model.Play("step", i, _clips).ClipId;
                Assert.That(next, Is.Not.EqualTo(previous), "play " + i);
                previous = next;
            }
        }

        [Test]
        public void TheRollSkipsOverTheLastClip()
        {
            var model = Model(new SoundSpec(sounds: new[] { new SoundEntry("step", _threeClips) }));

            // 1 回目は 3 つから、2 回目は直前の step.b を抜いた 2 つから選ぶ。
            Roll(0.5, 0.0, 0.0, 0.6, 0.0, 0.0);
            var first = model.Play("step", 0.0, _clips);
            var second = model.Play("step", 1.0, _clips);

            Assert.That(first.ClipId, Is.EqualTo("step.b"));
            Assert.That(second.ClipId, Is.EqualTo("step.c"));
        }

        [Test]
        public void MissingClipsAreLeftOutOfThePick()
        {
            var model = Model(new SoundSpec(sounds: new[] { new SoundEntry("hit", _oneClipGone) }));
            Roll(0.0, 0.0, 0.0, 0.0);

            var first = model.Play("hit", 0.0, _clips);
            var second = model.Play("hit", 1.0, _clips);

            Assert.That(first.ClipId, Is.EqualTo("hit.a"));
            Assert.That(second.ClipId, Is.EqualTo("hit.a"), "the only clip left plays again");
        }

        [Test]
        public void ARowWithoutClipsPlaysNothing()
        {
            var model = Model(new SoundSpec(sounds: new[]
            {
                new SoundEntry("mute", Array.Empty<string>()),
                new SoundEntry("gone", _everyClipGone),
            }));

            Assert.That(model.Play("mute", 0.0, _clips).Outcome, Is.EqualTo(SoundOutcome.NoClip));
            Assert.That(model.Play("gone", 0.0, _clips).Outcome, Is.EqualTo(SoundOutcome.NoClip));
            Assert.That(model.ActiveCount, Is.Zero);
        }

        [Test]
        public void AKeyWithNoRowPlaysTheClipOfTheSameIdWithTheDefaults()
        {
            var model = Model(SoundSpec.Default);
            Roll(0.5, 0.5);

            var coin = model.Play(" coin ", 0.0, _clips);

            Assert.That(coin.Outcome, Is.EqualTo(SoundOutcome.Played));
            Assert.That(coin.Key, Is.EqualTo("coin"));
            Assert.That(coin.ClipId, Is.EqualTo("coin"));
            Assert.That(coin.Volume, Is.EqualTo(1f));
            Assert.That(coin.Pitch, Is.EqualTo(1f));
        }

        [Test]
        public void AKeyWithNoRowAndNoClipIsUnknown()
        {
            var model = Model(SoundSpec.Default);

            Assert.That(model.Play("missing", 0.0, _clips).Outcome, Is.EqualTo(SoundOutcome.UnknownKey));
            Assert.That(model.Play(" ", 0.0, _clips).Outcome, Is.EqualTo(SoundOutcome.UnknownKey));
            Assert.That(model.Play(null, 0.0, _clips).Outcome, Is.EqualTo(SoundOutcome.UnknownKey));
        }

        [Test]
        public void TheJitterMovesTheVolumeDownAndThePitchBothWays()
        {
            var model = Model(new SoundSpec(sounds: new[] { new SoundEntry("coin", volume: 0.8f, volumeJitter: 0.5f, pitchJitter: 0.2f) }));
            Roll(0.5, 0.0, 0.0, 0.75);

            var low = model.Play("coin", 0.0, _clips);
            var high = model.Play("coin", 1.0, _clips);

            Assert.That(low.Volume, Is.EqualTo(0.6f).Within(1e-6f));
            Assert.That(low.Pitch, Is.EqualTo(0.8f).Within(1e-6f));
            Assert.That(high.Volume, Is.EqualTo(0.8f).Within(1e-6f));
            Assert.That(high.Pitch, Is.EqualTo(1.1f).Within(1e-6f));
        }

        [Test]
        public void PlayingAgainSoonerThanTheIntervalIsRefused()
        {
            var model = Model(new SoundSpec(sounds: new[] { new SoundEntry("coin", minIntervalSeconds: 0.1f) }));

            Assert.That(model.Play("coin", 10.0, _clips).Played, Is.True);
            Assert.That(model.Play("coin", 10.05, _clips).Outcome, Is.EqualTo(SoundOutcome.TooSoon));
            Assert.That(model.Play("coin", 10.25, _clips).Played, Is.True);
            Assert.That(model.CountOf("coin"), Is.EqualTo(2));
        }

        [Test]
        public void TheRowLimitStopsTheOldestOfThatRow()
        {
            var model = Model(new SoundSpec(sounds: new[]
            {
                new SoundEntry("coin", maxVoices: 2),
                new SoundEntry("alarm"),
            }));

            var first = model.Play("coin", 0.0, _clips);
            model.Play("alarm", 0.0, _clips);
            var second = model.Play("coin", 0.1, _clips);
            var third = model.Play("coin", 0.2, _clips);

            Assert.That(first.StoppedAnother, Is.False);
            Assert.That(second.StoppedAnother, Is.False);
            Assert.That(third.StoppedVoice, Is.EqualTo(first.Voice));
            Assert.That(model.CountOf("coin"), Is.EqualTo(2));
            Assert.That(model.ActiveCount, Is.EqualTo(3));
        }

        [Test]
        public void TheWholeLimitStopsTheOldestOfTheSameOrLowerPriority()
        {
            var model = Model(new SoundSpec(2, new[]
            {
                new SoundEntry("alarm", priority: 5),
                new SoundEntry("coin", priority: 1),
                new SoundEntry("step", _threeClips, priority: 1),
            }));

            var alarm = model.Play("alarm", 0.0, _clips);
            var coin = model.Play("coin", 0.1, _clips);
            var step = model.Play("step", 0.2, _clips);

            Assert.That(step.Played, Is.True);
            Assert.That(step.StoppedVoice, Is.EqualTo(coin.Voice), "the alarm has a higher priority and is kept");
            Assert.That(model.CountOf("alarm"), Is.EqualTo(1));
            Assert.That(model.ActiveCount, Is.EqualTo(2));
            Assert.That(alarm.Played, Is.True);
        }

        [Test]
        public void TheWholeLimitRefusesWhenEverySoundIsMoreImportant()
        {
            var model = Model(new SoundSpec(1, new[]
            {
                new SoundEntry("alarm", priority: 5),
                new SoundEntry("coin", priority: 1),
            }));

            var alarm = model.Play("alarm", 0.0, _clips);
            var coin = model.Play("coin", 0.1, _clips);

            Assert.That(coin.Outcome, Is.EqualTo(SoundOutcome.VoicesFull));
            Assert.That(coin.Voice, Is.EqualTo(SoundPlay.NoVoice));
            Assert.That(model.CountOf("alarm"), Is.EqualTo(1));
            Assert.That(model.Play("alarm", 0.2, _clips).StoppedVoice, Is.EqualTo(alarm.Voice), "the same priority stops the oldest");
        }

        [Test]
        public void ARefusedPlayDoesNotStartTheInterval()
        {
            var model = Model(new SoundSpec(1, new[]
            {
                new SoundEntry("alarm", priority: 5),
                new SoundEntry("coin", minIntervalSeconds: 1f),
            }));

            var alarm = model.Play("alarm", 0.0, _clips);
            var refused = model.Play("coin", 0.0, _clips);
            model.Stop(alarm.Voice);

            Assert.That(refused.Outcome, Is.EqualTo(SoundOutcome.VoicesFull));
            Assert.That(model.Play("coin", 0.5, _clips).Played, Is.True);
        }

        [Test]
        public void ASoundEndsAfterItsLengthOverThePitch()
        {
            var model = Model(new SoundSpec(sounds: new[] { new SoundEntry("coin", pitchJitter: 0.5f) }));
            Roll(0.0, 1.0 - 1e-9);
            var done = new List<int>();

            var coin = model.Play("coin", 0.0, _clips);

            Assert.That(coin.Pitch, Is.EqualTo(1.5f).Within(1e-5f));
            Assert.That(model.Expire(1.3, done), Is.Zero);
            Assert.That(model.Expire(1.34, done), Is.EqualTo(1));
            Assert.That(done, Is.EqualTo(new[] { coin.Voice }));
            Assert.That(model.ActiveCount, Is.Zero);
        }

        [Test]
        public void StopAndUseForgetTheSounds()
        {
            var model = Model(SoundSpec.Default);
            var stopped = new List<int>();

            var coin = model.Play("coin", 0.0, _clips);
            var alarm = model.Play("alarm", 0.0, _clips);

            Assert.That(model.Stop(coin.Voice), Is.True);
            Assert.That(model.Stop(coin.Voice), Is.False);
            model.Use(new SoundSpec(4), stopped);

            Assert.That(stopped, Is.EqualTo(new[] { alarm.Voice }));
            Assert.That(model.ActiveCount, Is.Zero);
            Assert.That(model.Spec.MaxVoices, Is.EqualTo(4));
        }

        [Test]
        public void TheSeededRandomRepeatsForTheSameSeed()
        {
            var first = SoundModel.SeededRandom(42UL);
            var second = SoundModel.SeededRandom(42UL);

            for (var i = 0; i < 10; i++)
            {
                var value = first();
                Assert.That(value, Is.EqualTo(second()));
                Assert.That(value, Is.GreaterThanOrEqualTo(0.0).And.LessThan(1.0));
            }
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var model = Model(SoundSpec.Default);

            Assert.Throws<ArgumentNullException>(() => new SoundModel(null, 1UL));
            Assert.Throws<ArgumentNullException>(() => new SoundModel(SoundSpec.Default, (Func<double>)null));
            Assert.Throws<ArgumentNullException>(() => model.Play("coin", 0.0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Play("coin", double.NaN, _clips));
            Assert.Throws<ArgumentNullException>(() => model.Expire(0.0, null));
            Assert.Throws<ArgumentNullException>(() => model.Use(null, new List<int>()));
            Assert.Throws<InvalidOperationException>(() => new SoundModel(SoundSpec.Default, () => 1.0).Play("coin", 0.0, _clips));
        }

        private SoundModel Model(SoundSpec spec)
        {
            return new SoundModel(spec, () => _rolls.Count > 0 ? _rolls.Dequeue() : 0.0);
        }

        private void Roll(params double[] rolls)
        {
            foreach (var roll in rolls)
            {
                _rolls.Enqueue(roll);
            }
        }

        private sealed class FakeClips : ISoundClips
        {
            private readonly Dictionary<string, float> _seconds = new Dictionary<string, float>(StringComparer.Ordinal);

            public void Add(string clipId, float seconds)
            {
                _seconds[clipId] = seconds;
            }

            public bool TryGetSeconds(string clipId, out float seconds)
            {
                return _seconds.TryGetValue(clipId, out seconds);
            }
        }
    }
}

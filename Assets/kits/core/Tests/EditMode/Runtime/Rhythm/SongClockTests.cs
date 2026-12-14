using System;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class SongClockTests
    {
        // 120 BPM は 1 拍 0.5 秒。2 進で割り切れる時刻だけを使い、比べる値に丸めの誤差を入れない。
        private static readonly TempoMap _tempo = TempoMap.Constant(120.0);

        private GameObject _host;
        private AudioSource _source;
        private double _dsp;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("SongClockTests");
            _source = _host.AddComponent<AudioSource>();
            _dsp = 100.0;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
        }

        [Test]
        public void BeforePlayTheClockStandsAtTheStart()
        {
            var clock = Create();

            Assert.That(clock.State, Is.EqualTo(SongClockState.Stopped));
            Assert.That(clock.AudioSeconds, Is.EqualTo(0.0));
            Assert.That(clock.Beat, Is.EqualTo(0.0));
        }

        [Test]
        public void TheBeatFollowsTheDspTime()
        {
            var clock = Create();

            clock.Play(0.5);

            Assert.That(clock.State, Is.EqualTo(SongClockState.Playing));
            Assert.That(clock.Seconds, Is.EqualTo(-0.5), "before the lead ends the song has not reached 0");
            Assert.That(clock.Beat, Is.EqualTo(-1.0));

            _dsp = 100.5;
            Assert.That(clock.Seconds, Is.EqualTo(0.0));
            Assert.That(clock.Beat, Is.EqualTo(0.0));

            _dsp = 101.75;
            Assert.That(clock.Seconds, Is.EqualTo(1.25));
            Assert.That(clock.Beat, Is.EqualTo(2.5));

            _dsp = 102.5;
            Assert.That(clock.Beat, Is.EqualTo(4.0));
            Assert.That(clock.Bar, Is.EqualTo(1));
        }

        [Test]
        public void TheBeatUsesTheTempoMapOffsetAndChanges()
        {
            var tempo = new TempoMap(new[] { new TempoChange(0.0, 120.0), new TempoChange(4.0, 60.0) }, 0.5);
            var clock = new SongClock(_source, tempo, () => _dsp);

            clock.Play(0.0);
            _dsp = 102.5;

            Assert.That(clock.Beat, Is.EqualTo(4.0));

            _dsp = 104.5;
            Assert.That(clock.Beat, Is.EqualTo(6.0));
        }

        [Test]
        public void ThePositionContinuesAcrossAPause()
        {
            var clock = Create();
            clock.Play(0.0);

            _dsp = 101.0;
            Assert.That(clock.Pause(), Is.True);
            Assert.That(clock.State, Is.EqualTo(SongClockState.Paused));
            Assert.That(clock.Seconds, Is.EqualTo(1.0));

            _dsp = 130.0;
            Assert.That(clock.Seconds, Is.EqualTo(1.0), "the position holds while paused");
            Assert.That(clock.Beat, Is.EqualTo(2.0));

            Assert.That(clock.Resume(), Is.True);
            Assert.That(clock.Seconds, Is.EqualTo(1.0), "it resumes where it paused");

            _dsp = 130.5;
            Assert.That(clock.Seconds, Is.EqualTo(1.5));
            Assert.That(clock.Beat, Is.EqualTo(3.0));
        }

        [Test]
        public void SeveralPausesAddUp()
        {
            var clock = Create();
            clock.Play(0.0);

            _dsp = 100.5;
            clock.Pause();
            _dsp = 110.0;
            clock.Resume();
            _dsp = 110.5;
            clock.Pause();
            _dsp = 200.0;
            clock.Resume();
            _dsp = 201.0;

            Assert.That(clock.Seconds, Is.EqualTo(2.0));
            Assert.That(clock.Beat, Is.EqualTo(4.0));
        }

        [Test]
        public void APauseDuringTheLeadKeepsTheCountIn()
        {
            var clock = Create();
            clock.Play(1.0);

            _dsp = 100.25;
            clock.Pause();
            Assert.That(clock.Seconds, Is.EqualTo(-0.75));

            _dsp = 105.0;
            clock.Resume();
            Assert.That(clock.Seconds, Is.EqualTo(-0.75));

            _dsp = 105.75;
            Assert.That(clock.Seconds, Is.EqualTo(0.0));
        }

        [Test]
        public void ADspTimeThatGoesBackDoesNotRewindTheSong()
        {
            var clock = Create();
            clock.Play(0.0);
            _dsp = 102.0;
            clock.Pause();

            _dsp = 1.0;
            clock.Resume();

            Assert.That(clock.Seconds, Is.EqualTo(2.0));
        }

        [Test]
        public void TheOffsetIsTakenFromThePosition()
        {
            var clock = Create();
            clock.OffsetMs = 125.0;
            clock.Play(0.0);

            _dsp = 101.0;

            Assert.That(clock.AudioSeconds, Is.EqualTo(1.0));
            Assert.That(clock.Seconds, Is.EqualTo(0.875));
            Assert.That(clock.Beat, Is.EqualTo(1.75));
        }

        [Test]
        public void ANegativeOffsetMovesThePositionLater()
        {
            var clock = Create();
            clock.OffsetMs = -250.0;
            clock.Play(0.0);

            _dsp = 101.0;

            Assert.That(clock.Seconds, Is.EqualTo(1.25));
        }

        [Test]
        public void PlayCanStartPartWayIntoTheSong()
        {
            var clock = Create();

            clock.Play(0.5, 10.0);

            Assert.That(clock.Seconds, Is.EqualTo(9.5));
            _dsp = 100.5;
            Assert.That(clock.Seconds, Is.EqualTo(10.0));
            Assert.That(clock.Beat, Is.EqualTo(20.0));
        }

        [Test]
        public void PlayingAgainStartsOver()
        {
            var clock = Create();
            clock.Play(0.0);
            _dsp = 110.0;
            clock.Pause();

            clock.Play(0.0);

            Assert.That(clock.State, Is.EqualTo(SongClockState.Playing));
            Assert.That(clock.Seconds, Is.EqualTo(0.0));
        }

        [Test]
        public void StopHoldsThePositionItStoppedAt()
        {
            var clock = Create();
            clock.Play(0.0);
            _dsp = 101.5;

            clock.Stop();
            _dsp = 120.0;

            Assert.That(clock.State, Is.EqualTo(SongClockState.Stopped));
            Assert.That(clock.AudioSeconds, Is.EqualTo(1.5));
            Assert.That(clock.Resume(), Is.False, "a stopped song is started again with Play");
        }

        [Test]
        public void PauseAndResumeOnlyActInTheirState()
        {
            var clock = Create();

            Assert.That(clock.Pause(), Is.False);
            Assert.That(clock.Resume(), Is.False);

            clock.Play(0.0);
            Assert.That(clock.Resume(), Is.False);
            Assert.That(clock.Pause(), Is.True);
            Assert.That(clock.Pause(), Is.False);
        }

        [Test]
        public void PlayRefusesAStartPastTheEndOfTheClip()
        {
            var clip = AudioClip.Create("SongClockTests", 44100, 1, 44100, false);
            try
            {
                _source.clip = clip;
                var clock = Create();

                Assert.Throws<ArgumentOutOfRangeException>(() => clock.Play(0.0, 1.0));
                Assert.That(clock.State, Is.EqualTo(SongClockState.Stopped));
                Assert.DoesNotThrow(() => clock.Play(0.0, 0.5));
            }
            finally
            {
                _source.clip = null;
                Object.DestroyImmediate(clip);
            }
        }

        [TestCase(-0.1)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void PlayRefusesABadLead(double lead)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Create().Play(lead));
        }

        [TestCase(-1.0)]
        [TestCase(double.NaN)]
        public void PlayRefusesABadStart(double start)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Create().Play(0.0, start));
        }

        [TestCase(double.NaN)]
        [TestCase(1000.5)]
        [TestCase(-1000.5)]
        public void TheOffsetMustBeFiniteAndInRange(double offsetMs)
        {
            var clock = Create();

            Assert.Throws<ArgumentOutOfRangeException>(() => clock.OffsetMs = offsetMs);
            Assert.That(clock.OffsetMs, Is.EqualTo(0.0));
        }

        [Test]
        public void ADspTimeThatIsNotANumberIsAnError()
        {
            var clock = Create();
            _dsp = double.NaN;

            Assert.Throws<InvalidOperationException>(() => clock.Play(0.0));
        }

        [Test]
        public void TheSourceAndTempoAreRequired()
        {
            Assert.Throws<ArgumentNullException>(() => new SongClock(null, _tempo));
            Assert.Throws<ArgumentNullException>(() => new SongClock(_source, null));
        }

        [Test]
        public void ADestroyedSourceIsAnError()
        {
            var clock = Create();
            Object.DestroyImmediate(_source);

            Assert.Throws<InvalidOperationException>(() => clock.Play(0.0));
        }

        private SongClock Create()
        {
            return new SongClock(_source, _tempo, () => _dsp);
        }
    }
}

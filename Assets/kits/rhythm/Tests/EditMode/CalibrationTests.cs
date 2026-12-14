using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Rhythm.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Rhythm.Tests
{
    // 120 BPM で 1 拍 0.5 秒。拍の 31.25ms (2 進で割り切れる) 後に叩き、測った補正値がその値になるかを見る。
    public sealed class CalibrationTests
    {
        private const int _beats = 8;
        private const double _lateSeconds = 0.03125;

        private readonly List<string> _lines = new List<string>();
        private readonly List<string> _warnings = new List<string>();
        private GameObject _host;
        private AudioSource _source;
        private MemoryStorage _storage;
        private LatencySettingsStore _store;
        private double _dsp;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("CalibrationTests");
            _source = _host.AddComponent<AudioSource>();
            _storage = new MemoryStorage();
            _store = new LatencySettingsStore(_storage, LatencySettingsStore.DefaultSlot, null, 0.0, _warnings.Add);
            _dsp = 100.0;
            _lines.Clear();
            _warnings.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
        }

        [Test]
        public void TapsOnTheBeatGiveTheOffsetAndSaveIt()
        {
            using (var calibration = Create())
            {
                calibration.Start(0.0);
                for (var beat = 0; beat < _beats; beat++)
                {
                    var tap = 100.0 + (beat * 0.5) + _lateSeconds;

                    // 叩きを読むのは叩いた後のフレームなので、今の時刻を少し進めてから渡す。
                    _dsp = tap + 0.015625;
                    Assert.That(calibration.Tap(tap), Is.True);
                }

                Assert.That(calibration.IsDue, Is.False, "the last beat's late taps are still awaited");
                _dsp = 100.0 + calibration.EndSeconds;
                Assert.That(calibration.IsDue, Is.True);

                var result = calibration.Finish();

                Assert.That(result.Status, Is.EqualTo(LatencyCalibrationStatus.Measured));
                Assert.That(result.OffsetMs, Is.EqualTo(_lateSeconds * 1000.0).Within(1e-6));
                Assert.That(calibration.Saved, Is.True);
                Assert.That(calibration.State, Is.EqualTo(CalibrationState.Finished));
                Assert.That(calibration.Clock.State, Is.EqualTo(SongClockState.Stopped));
                Assert.That(_store.Load(), Is.EqualTo(_lateSeconds * 1000.0).Within(1e-6));
                Assert.That(_lines, Has.Count.EqualTo(1));
                Assert.That(_lines[0], Does.StartWith(Rhythm.Core.Log.Tag + " latency offset set to "));
            }
        }

        [Test]
        public void TapsAreMeasuredWithoutTheCurrentOffset()
        {
            using (var calibration = Create())
            {
                calibration.Clock.OffsetMs = 200.0;
                calibration.Start(0.0);
                Assert.That(calibration.Clock.OffsetMs, Is.EqualTo(0.0));

                _dsp = 100.5 + _lateSeconds;
                calibration.Tap(_dsp);

                Assert.That(calibration.Taps[0], Is.EqualTo(0.5 + _lateSeconds).Within(1e-9));
            }
        }

        [Test]
        public void TooFewTapsKeepTheSavedOffset()
        {
            _store.Save(12.0);
            using (var calibration = Create())
            {
                calibration.Start(0.0);
                for (var beat = 0; beat < 3; beat++)
                {
                    _dsp = 100.0 + (beat * 0.5);
                    calibration.Tap(_dsp);
                }

                var result = calibration.Finish();

                Assert.That(result.Status, Is.EqualTo(LatencyCalibrationStatus.TooFewTaps));
                Assert.That(calibration.Saved, Is.False);
                Assert.That(_store.Load(), Is.EqualTo(12.0));
                Assert.That(_lines[0], Does.Contain("latency offset kept"));
            }
        }

        [Test]
        public void PressesFromTheControlsAreTaps()
        {
            var json = Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text;
            var input = 10.0;
            using (var controls = Controls.Load(json, 4, new InputClock(() => input, () => _dsp)))
            using (var calibration = Create())
            {
                calibration.Start(0.0);
                _dsp = 100.5;
                input = 10.5;
                controls.Push(0, true, 10.5);
                controls.Push(0, false, 10.5);
                controls.Push(3, true, 10.5);

                Assert.That(calibration.Feed(controls), Is.EqualTo(2), "releases are not taps");
                Assert.That(calibration.Taps, Is.EqualTo(new[] { 0.5, 0.5 }));
            }
        }

        [Test]
        public void TapsOutsideARunAreIgnored()
        {
            using (var calibration = Create())
            {
                Assert.That(calibration.Tap(_dsp), Is.False);
                Assert.Throws<InvalidOperationException>(() => calibration.Finish());

                calibration.Start(0.0);
                calibration.Tap(_dsp);
                calibration.Cancel();

                Assert.That(calibration.State, Is.EqualTo(CalibrationState.Idle));
                Assert.That(calibration.Taps, Is.Empty);
                Assert.That(calibration.Tap(_dsp), Is.False);
                Assert.That(_storage.Slots, Is.Empty, "a cancelled run saves nothing");
            }
        }

        [Test]
        public void AnEmptyClickClipIsMadeAndDisposed()
        {
            var calibration = Create();
            var clicks = calibration.Clicks;

            Assert.That(clicks, Is.Not.Null);
            Assert.That(clicks.name, Is.EqualTo(ClickTrack.ClipName));
            Assert.That(clicks.length, Is.GreaterThanOrEqualTo((float)((_beats - 1) * 0.5)));

            calibration.Start(0.0);
            Assert.That(_source.clip, Is.SameAs(clicks));

            calibration.Dispose();
            Assert.That(clicks == null, Is.True, "the made clip is destroyed");
        }

        [Test]
        public void ASetClickClipIsKept()
        {
            var clip = AudioClip.Create("OwnClicks", 44100, 1, 44100, false);
            try
            {
                var calibration = new Calibration(_source, _store, beats: _beats, clicks: clip, dspTime: () => _dsp, log: _lines.Add);
                Assert.That(calibration.Clicks, Is.SameAs(clip));
                calibration.Dispose();
                Assert.That(clip == null, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void RefusesARunThatCannotGiveAnOffset()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Calibration(_source, _store, beats: LatencyCalibrationSpec.DefaultMinTaps - 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Calibration(_source, _store, bpm: 0.0));
            Assert.Throws<ArgumentNullException>(() => new Calibration(null, _store));
            Assert.Throws<ArgumentNullException>(() => new Calibration(_source, null));
        }

        private Calibration Create()
        {
            return new Calibration(_source, _store, Calibration.DefaultBpm, _beats, null, () => _dsp, _lines.Add);
        }

        private sealed class MemoryStorage : ISaveStorage
        {
            public Dictionary<string, string> Slots { get; } = new Dictionary<string, string>();

            public bool TryRead(string slot, out string text)
            {
                return Slots.TryGetValue(slot, out text);
            }

            public void Write(string slot, string text)
            {
                Slots[slot] = text;
            }

            public void Delete(string slot) => Slots.Remove(slot);
        }
    }
}

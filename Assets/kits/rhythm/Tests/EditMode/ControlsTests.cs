using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Rhythm.Core;
using Rhythm.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using static Rhythm.Tests.TestCharts;
using Object = UnityEngine.Object;

namespace Rhythm.Tests
{
    // Input System の時計と dspTime は別々に進めた値を渡し、時刻の直しがどちらの時計を使ったかで結果が分かれるようにする。
    public sealed class ControlsTests
    {
        private GameObject _host;
        private AudioSource _source;
        private double _input;
        private double _dsp;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("ControlsTests");
            _source = _host.AddComponent<AudioSource>();
            _input = 10.0;
            _dsp = 100.0;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
        }

        [Test]
        public void AnInputTimeIsTurnedIntoTheDspTimeOfTheSameMoment()
        {
            var clock = new InputClock(() => _input, () => _dsp);

            Assert.That(clock.ToDsp(10.0), Is.EqualTo(100.0));
            Assert.That(clock.ToDsp(9.75), Is.EqualTo(99.75), "a quarter second old on the input clock is a quarter second old on the DSP clock");

            _dsp = 250.0;
            Assert.That(clock.ToDsp(9.75), Is.EqualTo(249.75));
            Assert.That(clock.ToDsp(10.5), Is.EqualTo(250.0), "an event ahead of the input clock is taken as now");
        }

        [Test]
        public void TheInputClockRefusesTimesThatAreNotNumbers()
        {
            var clock = new InputClock(() => _input, () => _dsp);
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.ToDsp(double.NaN));

            _dsp = double.PositiveInfinity;
            Assert.Throws<InvalidOperationException>(() => clock.ToDsp(10.0));
        }

        [Test]
        public void TheKitInputActionsHaveEveryLaneOnTheKeyboardAndTheGamepad()
        {
            using (var controls = Load(Spec.DefaultLaneCount))
            {
                Assert.That(controls.LaneCount, Is.EqualTo(Spec.DefaultLaneCount));
                for (var lane = 0; lane < controls.LaneCount; lane++)
                {
                    var action = controls.Lane(lane);
                    Assert.That(action.name, Is.EqualTo(InputActions.Lane(lane)));
                    Assert.That(HasBinding(action, "<Keyboard>"), Is.True, action.name + " on the keyboard");
                    Assert.That(HasBinding(action, "<Gamepad>"), Is.True, action.name + " on the gamepad");
                }

                Assert.That(controls.TryRead(out _), Is.False, "nothing is pressed while the map is off");
            }
        }

        [Test]
        public void TheKitInputActionsPauseWithEscapeAndTheGamepadStart()
        {
            using (var controls = Load(Spec.DefaultLaneCount))
            {
                var pause = controls.Pause;

                Assert.That(pause, Is.Not.Null);
                Assert.That(SettingsMenuHost.PathOf(pause), Is.EqualTo(InputActions.PausePath));
                Assert.That(Paths(pause), Is.EquivalentTo(new[] { "<Keyboard>/escape", "<Gamepad>/start" }));
            }
        }

        [Test]
        public void InputActionsWithoutAPauseStillDriveTheLanes()
        {
            var json = "{ \"name\": \"NoPause\", \"maps\": [ { \"name\": \"Rhythm\", \"actions\": [ { \"name\": \"Lane0\", \"type\": \"Button\" } ], \"bindings\": [] } ] }";

            using (var controls = Controls.Load(json, 1))
            {
                Assert.That(controls.Pause, Is.Null);
                Assert.That(controls.LaneCount, Is.EqualTo(1));
            }
        }

        [Test]
        public void MoreLanesThanTheInputActionsHaveAreRefused()
        {
            Assert.Throws<ArgumentException>(() => Load(Spec.DefaultLaneCount + 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Load(0));
            Assert.Throws<FormatException>(() => Controls.Load("{ not json", 4));
            Assert.Throws<ArgumentNullException>(() => Controls.Load(null, 4));
        }

        [Test]
        public void APushedPressIsQueuedWithItsDspTime()
        {
            using (var controls = Load(Spec.DefaultLaneCount))
            {
                controls.Push(2, true, 9.75);
                controls.Push(2, false, 9.875);

                Assert.That(controls.Pending, Is.EqualTo(2));
                Assert.That(controls.TryRead(out var press), Is.True);
                Assert.That(press.Lane, Is.EqualTo(2));
                Assert.That(press.IsPress, Is.True);
                Assert.That(press.DspTime, Is.EqualTo(99.75));
                Assert.That(controls.TryRead(out var release), Is.True);
                Assert.That(release.IsPress, Is.False);
                Assert.That(release.DspTime, Is.EqualTo(99.875));
                Assert.That(controls.TryRead(out _), Is.False);

                Assert.Throws<ArgumentOutOfRangeException>(() => controls.Push(4, true, 10.0));
            }
        }

        [Test]
        public void FeedJudgesAtTheBeatOfThePressNotOfTheFrame()
        {
            var game = GameOf(Tap("a", 0, 4.0));
            var song = new SongClock(_source, Tempo, () => _dsp);
            song.Play(0.0);
            using (var controls = Load(Spec.DefaultLaneCount))
            {
                var fed = new List<LaneInput>();
                controls.Fed += fed.Add;

                // 拍 4 は曲の 2 秒。押したのはちょうど 2 秒で、フレームで読んだのはその 62.5ms 後。
                _dsp = 102.0625;
                _input = 20.0625;
                controls.Push(0, true, 20.0);

                Assert.That(controls.Feed(game, song), Is.EqualTo(1));
                Assert.That(fed, Has.Count.EqualTo(1));
                Assert.That(game.Judgments, Has.Count.EqualTo(1));
                Assert.That(game.Judgments[0].Result.TierId, Is.EqualTo(JudgeWindows.DefaultPerfectId), "the frame's delay is not counted");
                Assert.That(game.Judgments[0].Result.OffsetSeconds, Is.EqualTo(0.0).Within(1e-9));
                Assert.That(game.Judgments[0].Beat, Is.EqualTo(4.0).Within(1e-9));
            }
        }

        [Test]
        public void FeedReleasesAHold()
        {
            var game = GameOf(Hold("h", 1, 2.0, 2.0));
            var song = new SongClock(_source, Tempo, () => _dsp);
            song.Play(0.0);
            using (var controls = Load(Spec.DefaultLaneCount))
            {
                _dsp = 101.0;
                _input = 11.0;
                controls.Push(1, true, 11.0);
                controls.Feed(game, song);
                Assert.That(game.IsHolding(1), Is.True);

                _dsp = 102.0;
                _input = 12.0;
                controls.Push(1, false, 12.0);
                controls.Feed(game, song);

                Assert.That(game.IsHolding(1), Is.False);
                Assert.That(game.Judgments[1].Part, Is.EqualTo(NotePart.Tail));
                Assert.That(game.Judgments[1].IsMiss, Is.False, "released at the end of the hold");
            }
        }

        [Test]
        public void InputWhileTheSongIsPausedIsDropped()
        {
            var game = GameOf(Tap("a", 0, 4.0));
            var song = new SongClock(_source, Tempo, () => _dsp);
            song.Play(0.0);
            _dsp = 101.0;
            song.Pause();
            using (var controls = Load(Spec.DefaultLaneCount))
            {
                var fed = 0;
                controls.Fed += _ => fed++;
                controls.Push(0, true, _input);

                Assert.That(controls.Feed(game, song), Is.Zero);
                Assert.That(controls.Pending, Is.Zero, "the press is not kept for after the pause");
                Assert.That(fed, Is.Zero);
                Assert.That(game.Judgments, Is.Empty);
            }
        }

        [Test]
        public void DisposedControlsCannotBeEnabledAgain()
        {
            var controls = Load(Spec.DefaultLaneCount);
            controls.Enable();
            Assert.That(controls.IsEnabled, Is.True);

            controls.Dispose();
            controls.Enable();

            Assert.That(controls.IsEnabled, Is.False);
            Assert.DoesNotThrow(controls.Dispose);
        }

        private Controls Load(int laneCount)
        {
            var json = Resources.Load<TextAsset>(ResourcePaths.InputActionsPath);
            Assert.That(json, Is.Not.Null, "Resources/" + ResourcePaths.InputActionsPath + ".json");
            return Controls.Load(json.text, laneCount, new InputClock(() => _input, () => _dsp));
        }

        private static List<string> Paths(InputAction action)
        {
            var paths = new List<string>();
            foreach (var binding in action.bindings)
            {
                paths.Add(binding.path);
            }

            return paths;
        }

        private static bool HasBinding(InputAction action, string device)
        {
            foreach (var binding in action.bindings)
            {
                if (!binding.isComposite && binding.path != null && binding.path.StartsWith(device, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}

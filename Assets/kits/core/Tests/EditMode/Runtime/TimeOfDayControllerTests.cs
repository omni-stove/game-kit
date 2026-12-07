using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class TimeOfDayControllerTests
    {
        // 1 日 240 秒なので、10 秒で 1 時間進む。
        private const float _dayLength = 240f;

        private const float _angleTolerance = 0.01f;

        private const float _tolerance = 1e-4f;

        private static readonly TimeOfDayKeyframe _morning = new TimeOfDayKeyframe(6f, new PaletteColor(1f, 0.5f, 0f), 0.4f, 10f, 90f);

        private static readonly TimeOfDayKeyframe _evening = new TimeOfDayKeyframe(18f, new PaletteColor(0f, 0.5f, 1f), 0.8f, 30f, 200f);

        private readonly List<Object> _objects = new List<Object>();
        private TimeOfDayController _controller;
        private Light _light;
        private Func<TimeOfDaySpec> _tuningSource;
        private Light _renderSun;

        [SetUp]
        public void SetUp()
        {
            _tuningSource = TimeOfDayController.TuningSource;
            _renderSun = RenderSettings.sun;
            _light = NewLight("TimeOfDayControllerTests.Light");

            var go = Track(new GameObject("TimeOfDayControllerTests.TimeOfDay"));
            _controller = go.AddComponent<TimeOfDayController>();
            _controller.TargetLight = _light;
            _controller.ApplySpec(Spec(false));
        }

        [TearDown]
        public void TearDown()
        {
            if (_controller != null)
            {
                _controller.RestoreLight();
            }

            foreach (var o in _objects)
            {
                if (o != null)
                {
                    Object.DestroyImmediate(o);
                }
            }

            _objects.Clear();
            RenderSettings.sun = _renderSun;
            TimeOfDayController.TuningSource = _tuningSource;
            TimeOfDayController.ReloadTuning();
        }

        [Test]
        public void TheStartHourKeyframeLightsTheScene()
        {
            Assert.That(_controller.Hours, Is.EqualTo(6f));
            Assert.That(_controller.Day, Is.EqualTo(0));
            Assert.That(_controller.Current, Is.EqualTo(_morning.Light));
            AssertLight(new Color(1f, 0.5f, 0f), 0.4f, 10f, 90f);
        }

        [Test]
        public void AdvancingChangesTheColourAndTheDirection()
        {
            var passed = _controller.Advance(60f);

            Assert.That(passed, Is.EqualTo(0));
            Assert.That(_controller.Hours, Is.EqualTo(12f).Within(_tolerance));
            AssertLight(new Color(0.5f, 0.5f, 0.5f), 0.6f, 20f, 145f);

            _controller.Advance(90f);

            Assert.That(_controller.Hours, Is.EqualTo(21f).Within(_tolerance));
            AssertLight(new Color(0.25f, 0.5f, 0.75f), 0.7f, 25f, 172.5f);
        }

        [Test]
        public void CrossingMidnightTellsEachNewDay()
        {
            var days = new List<int>();
            _controller.DayPassed += days.Add;
            _controller.SetHours(23f);

            Assert.That(_controller.Advance(20f), Is.EqualTo(1));
            Assert.That(_controller.Day, Is.EqualTo(1));
            Assert.That(_controller.Hours, Is.EqualTo(1f).Within(_tolerance));

            Assert.That(_controller.Advance(_dayLength * 2f), Is.EqualTo(2));
            Assert.That(_controller.Day, Is.EqualTo(3));
            Assert.That(days, Is.EqualTo(new[] { 1, 2, 3 }));
        }

        [Test]
        public void APausedSpecKeepsTheHourAndTheLight()
        {
            _controller.ApplySpec(Spec(true));

            Assert.That(_controller.Paused, Is.True);
            Assert.That(_controller.Advance(100f), Is.EqualTo(0));
            Assert.That(_controller.Hours, Is.EqualTo(6f));
            AssertLight(new Color(1f, 0.5f, 0f), 0.4f, 10f, 90f);

            _controller.Paused = false;
            _controller.Advance(60f);

            Assert.That(_controller.Hours, Is.EqualTo(12f).Within(_tolerance));
        }

        [Test]
        public void SettingTheHourShowsItsLightAtOnce()
        {
            _controller.SetHours(18f);

            Assert.That(_controller.Current, Is.EqualTo(_evening.Light));
            AssertLight(new Color(0f, 0.5f, 1f), 0.8f, 30f, 200f);
        }

        [Test]
        public void WithoutALightTheClockRunsAndNoLightIsTouched()
        {
            var other = NewLight("TimeOfDayControllerTests.Other");
            RenderSettings.sun = other;
            var go = Track(new GameObject("TimeOfDayControllerTests.NoLight"));
            var controller = go.AddComponent<TimeOfDayController>();
            controller.ApplySpec(Spec(false));

            controller.Advance(60f);

            Assert.That(controller.TargetLight, Is.Null, "an empty reference is not filled in");
            Assert.That(controller.Hours, Is.EqualTo(12f).Within(_tolerance));
            Assert.That(controller.Current, Is.Null);
            Assert.That(other.color, Is.EqualTo(Color.red));
            Assert.That(other.intensity, Is.EqualTo(0.7f));
            Assert.That(Quaternion.Angle(other.transform.rotation, Quaternion.identity), Is.LessThan(_angleTolerance));
        }

        [Test]
        public void RestoringPutsTheLightBackAsTheSceneMadeIt()
        {
            _controller.Advance(60f);

            _controller.RestoreLight();

            Assert.That(_light.color, Is.EqualTo(Color.red));
            Assert.That(_light.intensity, Is.EqualTo(0.7f));
            Assert.That(Quaternion.Angle(_light.transform.rotation, Quaternion.identity), Is.LessThan(_angleTolerance));
            Assert.That(_controller.Current, Is.Null);
        }

        [Test]
        public void TheLightFilterIsMultipliedIntoTheLightOfEveryHour()
        {
            _controller.SetLightFilter(new Color(0.5f, 1f, 1f), 0.5f);

            Assert.That(_controller.LightTint, Is.EqualTo(new Color(0.5f, 1f, 1f)));
            Assert.That(_controller.LightIntensityScale, Is.EqualTo(0.5f));
            AssertLight(new Color(0.5f, 0.5f, 0f), 0.2f, 10f, 90f);

            _controller.Advance(60f);

            AssertLight(new Color(0.25f, 0.5f, 0.5f), 0.3f, 20f, 145f);
            Assert.That(_controller.Current.Value.Intensity, Is.EqualTo(0.6f).Within(_tolerance), "the filter does not change the hour's light itself");

            _controller.ClearLightFilter();

            AssertLight(new Color(0.5f, 0.5f, 0.5f), 0.6f, 20f, 145f);
        }

        [Test]
        public void RestoringWithAFilterPutsBackTheLightAsTheSceneMadeIt()
        {
            _controller.SetLightFilter(Color.white, 0.5f);
            _controller.Advance(60f);

            _controller.RestoreLight();
            _controller.SetLightFilter(Color.white, 0.25f);

            Assert.That(_light.color, Is.EqualTo(Color.red));
            Assert.That(_light.intensity, Is.EqualTo(0.7f), "a filter set after restoring does not write the light again");
            Assert.That(Quaternion.Angle(_light.transform.rotation, Quaternion.identity), Is.LessThan(_angleTolerance));
        }

        [Test]
        public void ANegativeIntensityScaleIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _controller.SetLightFilter(Color.white, -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _controller.SetLightFilter(Color.white, float.NaN));
            Assert.That(_controller.LightIntensityScale, Is.EqualTo(1f));
        }

        [Test]
        public void SwappingTheLightRestoresTheOldOne()
        {
            var next = NewLight("TimeOfDayControllerTests.Next");

            _controller.TargetLight = next;

            Assert.That(_light.color, Is.EqualTo(Color.red));
            Assert.That(_light.intensity, Is.EqualTo(0.7f));
            Assert.That(next.intensity, Is.EqualTo(0.4f).Within(_tolerance));
        }

        [Test]
        public void TheWiredJsonIsReadBeforeTheTuningSource()
        {
            TimeOfDayController.TuningSource = () => Spec(true);
            var json = Track(new TextAsset("{\"dayLengthSeconds\": 60, \"startHours\": 18}"));
            var go = Track(new GameObject("TimeOfDayControllerTests.Json"));
            var controller = go.AddComponent<TimeOfDayController>();

            Assert.That(controller.Spec.Paused, Is.True, "without a wired JSON the game's tuning source is used");

            controller.TimeOfDayTuning = json;

            Assert.That(controller.Spec.DayLengthSeconds, Is.EqualTo(60f));
            Assert.That(controller.Spec.Paused, Is.False);
            Assert.That(controller.Hours, Is.EqualTo(18f));
        }

        [Test]
        public void ABadJsonIsReportedAndTheFallbackIsUsed()
        {
            var fallback = Spec(false);
            LogAssert.Expect(LogType.Error, new Regex(@"(?s)^\[TimeOfDay\] .*dayLengthSeconds.*; using the default values instead$"));

            var read = TimeOfDayController.Read("{\"dayLengthSeconds\": -1}", "bad.json", fallback);

            Assert.That(read, Is.SameAs(fallback));
            Assert.That(TimeOfDayController.Read(null, "missing.json", fallback), Is.SameAs(fallback));
        }

        private static TimeOfDaySpec Spec(bool paused)
        {
            return new TimeOfDaySpec(_dayLength, 6f, paused, new[] { _morning, _evening });
        }

        private Light NewLight(string name)
        {
            var go = Track(new GameObject(name));
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = Color.red;
            light.intensity = 0.7f;
            return light;
        }

        private T Track<T>(T o)
            where T : Object
        {
            _objects.Add(o);
            return o;
        }

        private void AssertLight(Color color, float intensity, float pitch, float yaw)
        {
            Assert.That(_light.color.r, Is.EqualTo(color.r).Within(_tolerance), "r");
            Assert.That(_light.color.g, Is.EqualTo(color.g).Within(_tolerance), "g");
            Assert.That(_light.color.b, Is.EqualTo(color.b).Within(_tolerance), "b");
            Assert.That(_light.intensity, Is.EqualTo(intensity).Within(_tolerance), "intensity");
            Assert.That(
                Quaternion.Angle(_light.transform.rotation, Quaternion.Euler(pitch, yaw, 0f)),
                Is.LessThan(_angleTolerance),
                "direction");
        }
    }
}

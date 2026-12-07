using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TimeOfDaySpecTests
    {
        private const float _tolerance = 1e-4f;

        private static readonly TimeOfDayKeyframe _morning = new TimeOfDayKeyframe(6f, new PaletteColor(1f, 0.5f, 0f), 0.4f, 10f, 90f);

        private static readonly TimeOfDayKeyframe _evening = new TimeOfDayKeyframe(18f, new PaletteColor(0f, 0.5f, 1f), 0.8f, 30f, 200f);

        [Test]
        public void AKeyframeHourGivesThatKeyframe()
        {
            var spec = Spec(_morning, _evening);

            Assert.That(spec.LightAt(6f), Is.EqualTo(_morning.Light));
            Assert.That(spec.LightAt(18f), Is.EqualTo(_evening.Light));
        }

        [Test]
        public void BetweenKeyframesTheLightIsInterpolated()
        {
            var light = Spec(_morning, _evening).LightAt(12f);

            AssertLight(light, 0.5f, 0.5f, 0.5f, 0.6f, 20f, 145f);
        }

        [Test]
        public void AfterTheLastKeyframeTheLightRunsOnToTheFirstOfTheNextDay()
        {
            var spec = Spec(_morning, _evening);

            AssertLight(spec.LightAt(21f), 0.25f, 0.5f, 0.75f, 0.7f, 25f, 172.5f);
            AssertLight(spec.LightAt(0f), 0.5f, 0.5f, 0.5f, 0.6f, 20f, 145f);
            AssertLight(spec.LightAt(3f), 0.75f, 0.5f, 0.25f, 0.5f, 15f, 117.5f);
        }

        [Test]
        public void HoursOutsideTheDayWrap()
        {
            var spec = Spec(_morning, _evening);

            Assert.That(spec.LightAt(30f), Is.EqualTo(_morning.Light));
            Assert.That(spec.LightAt(-6f), Is.EqualTo(_evening.Light));
        }

        [TestCase(6f, false)]
        [TestCase(17.9f, false)]
        [TestCase(18f, true)]
        [TestCase(23f, true)]
        [TestCase(3f, true)]
        [TestCase(30f, false)]
        public void TheNightIsTheLastKeyframesWithoutInterpolating(float hours, bool night)
        {
            var dark = new TimeOfDayKeyframe(18f, new PaletteColor(0f, 0.5f, 1f), 0.8f, 30f, 200f, night: true);

            Assert.That(Spec(_morning, dark).IsNightAt(hours), Is.EqualTo(night));
        }

        [Test]
        public void AKeyframeIsDayUnlessMarkedNight()
        {
            Assert.That(_morning.Night, Is.False);
        }

        [Test]
        public void TheYawTurnsTheShortWayRound()
        {
            var spec = Spec(
                new TimeOfDayKeyframe(0f, new PaletteColor(1f, 1f, 1f), 1f, 45f, 350f),
                new TimeOfDayKeyframe(12f, new PaletteColor(1f, 1f, 1f), 1f, 45f, 10f));

            Assert.That(spec.LightAt(6f).YawDegrees, Is.EqualTo(0f).Within(_tolerance), "350 to 10 passes 0, not 180");
            Assert.That(spec.LightAt(3f).YawDegrees, Is.EqualTo(355f).Within(_tolerance));
            Assert.That(spec.LightAt(18f).YawDegrees, Is.EqualTo(0f).Within(_tolerance), "back from 10 to 350 also passes 0");
        }

        [Test]
        public void OneKeyframeLightsEveryHourTheSame()
        {
            var spec = Spec(_evening);

            Assert.That(spec.LightAt(0f), Is.EqualTo(_evening.Light));
            Assert.That(spec.LightAt(12f), Is.EqualTo(_evening.Light));
            Assert.That(spec.LightAt(23.9f), Is.EqualTo(_evening.Light));
        }

        [Test]
        public void KeyframesAreSortedByHour()
        {
            var spec = Spec(_evening, _morning);

            Assert.That(spec.Keyframes[0], Is.SameAs(_morning));
            Assert.That(spec.Keyframes[1], Is.SameAs(_evening));
            AssertLight(spec.LightAt(12f), 0.5f, 0.5f, 0.5f, 0.6f, 20f, 145f);
        }

        [Test]
        public void TheYawIsKeptWithinOneTurn()
        {
            var light = new TimeOfDayLight(new PaletteColor(1f, 1f, 1f), 1f, 0f, -90f);

            Assert.That(light.YawDegrees, Is.EqualTo(270f));
            Assert.That(new TimeOfDayLight(light.Color, 1f, 0f, 720f).YawDegrees, Is.EqualTo(0f));
        }

        [Test]
        public void TheDefaultsAreTheTwentyMinuteDayFromEight()
        {
            var spec = TimeOfDaySpec.Default;

            Assert.That(spec.DayLengthSeconds, Is.EqualTo(1200f));
            Assert.That(spec.StartHours, Is.EqualTo(8f));
            Assert.That(spec.Paused, Is.False);
            Assert.That(spec.Keyframes, Is.SameAs(TimeOfDaySpec.DefaultKeyframes));
            Assert.That(spec.Keyframes.Count, Is.EqualTo(8));
            AssertLight(spec.LightAt(12f), 1f, 0.97f, 0.9f, 1.1f, 70f, 180f);
            AssertLight(spec.LightAt(0f), 0.55f, 0.65f, 0.9f, 0.15f, 60f, 180f);
            AssertLight(spec.LightAt(18f), 1f, 0.55f, 0.3f, 0.4f, 5f, 270f);
        }

        [Test]
        public void TheDefaultKeyframesTurnLessThanHalfAWayBetweenNeighbours()
        {
            var keys = TimeOfDaySpec.DefaultKeyframes;
            for (var i = 0; i < keys.Count; i++)
            {
                var from = keys[i].Light.YawDegrees;
                var to = keys[(i + 1) % keys.Count].Light.YawDegrees;
                var step = Math.Abs(((to - from + 540f) % 360f) - 180f);

                Assert.That(step, Is.LessThan(180f), "keyframe " + i);
                Assert.That(i == 0 || keys[i].Hours > keys[i - 1].Hours, Is.True, "keyframe " + i + " is in hour order");
            }
        }

        [Test]
        public void ABadValueNamesItsArgument()
        {
            var empty = Assert.Throws<ArgumentException>(() => new TimeOfDaySpec(keyframes: Array.Empty<TimeOfDayKeyframe>()));
            var twice = Assert.Throws<ArgumentException>(() => Spec(_morning, new TimeOfDayKeyframe(6f, new PaletteColor(0f, 0f, 0f), 0f, 0f, 0f)));
            var nullKey = Assert.Throws<ArgumentException>(() => Spec(_morning, null));
            var dayLength = Assert.Throws<ArgumentOutOfRangeException>(() => new TimeOfDaySpec(0f));
            var start = Assert.Throws<ArgumentOutOfRangeException>(() => new TimeOfDaySpec(startHours: 24f));
            var hours = Assert.Throws<ArgumentOutOfRangeException>(() => new TimeOfDayKeyframe(-1f, new PaletteColor(0f, 0f, 0f), 0f, 0f, 0f));
            var intensity = Assert.Throws<ArgumentOutOfRangeException>(() => new TimeOfDayKeyframe(1f, new PaletteColor(0f, 0f, 0f), -1f, 0f, 0f));
            var pitch = Assert.Throws<ArgumentOutOfRangeException>(() => new TimeOfDayKeyframe(1f, new PaletteColor(0f, 0f, 0f), 0f, 91f, 0f));
            var yaw = Assert.Throws<ArgumentOutOfRangeException>(() => new TimeOfDayKeyframe(1f, new PaletteColor(0f, 0f, 0f), 0f, 0f, float.NaN));

            Assert.That(empty.ParamName, Is.EqualTo("keyframes"));
            Assert.That(twice.ParamName, Is.EqualTo("keyframes"));
            Assert.That(twice.Message, Does.Contain("hour 6"));
            Assert.That(nullKey.ParamName, Is.EqualTo("keyframes"));
            Assert.That(dayLength.ParamName, Is.EqualTo("dayLengthSeconds"));
            Assert.That(start.ParamName, Is.EqualTo("startHours"));
            Assert.That(hours.ParamName, Is.EqualTo("hours"));
            Assert.That(intensity.ParamName, Is.EqualTo("intensity"));
            Assert.That(pitch.ParamName, Is.EqualTo("pitchDegrees"));
            Assert.That(yaw.ParamName, Is.EqualTo("yawDegrees"));
        }

        private static TimeOfDaySpec Spec(params TimeOfDayKeyframe[] keyframes)
        {
            return new TimeOfDaySpec(240f, 6f, false, keyframes);
        }

        private static void AssertLight(TimeOfDayLight light, float r, float g, float b, float intensity, float pitch, float yaw)
        {
            Assert.That(light.Color.R, Is.EqualTo(r).Within(_tolerance), "r");
            Assert.That(light.Color.G, Is.EqualTo(g).Within(_tolerance), "g");
            Assert.That(light.Color.B, Is.EqualTo(b).Within(_tolerance), "b");
            Assert.That(light.Intensity, Is.EqualTo(intensity).Within(_tolerance), "intensity");
            Assert.That(light.PitchDegrees, Is.EqualTo(pitch).Within(_tolerance), "pitch");
            Assert.That(light.YawDegrees, Is.EqualTo(yaw).Within(_tolerance), "yaw");
        }
    }
}

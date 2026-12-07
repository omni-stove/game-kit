using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TimeOfDayJsonTests
    {
        private const string _source = "time-of-day.json";

        private const string _dawn =
            "{\"hours\": 6.5, \"color\": [1, 0.6, 0.25], \"intensity\": 0.4, \"pitchDegrees\": 5, \"yawDegrees\": 90}";

        private const string _dusk =
            "{\"hours\": 19, \"color\": [0.2, 0.3, 0.8], \"intensity\": 0.1, \"pitchDegrees\": 12, \"yawDegrees\": 270, \"night\": true}";

        private static readonly string[] _expectedItemNames = { "dayLengthSeconds", "startHours", "paused", "keyframes" };

        private static readonly string[] _expectedKeyframeItemNames = { "hours", "color", "intensity", "pitchDegrees", "yawDegrees", "night" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = TimeOfDayJson.Parse(
                "{\"dayLengthSeconds\": 600, \"startHours\": 21.5, \"paused\": true, \"keyframes\": [" + _dusk + ", " + _dawn + "]}", _source);

            Assert.That(spec.DayLengthSeconds, Is.EqualTo(600f));
            Assert.That(spec.StartHours, Is.EqualTo(21.5f));
            Assert.That(spec.Paused, Is.True);
            Assert.That(spec.Keyframes.Count, Is.EqualTo(2));
            var dawn = spec.Keyframes[0];
            Assert.That(dawn.Hours, Is.EqualTo(6.5f), "keyframes are sorted by hour");
            Assert.That(dawn.Light.Color, Is.EqualTo(new PaletteColor(1f, 0.6f, 0.25f)));
            Assert.That(dawn.Light.Intensity, Is.EqualTo(0.4f));
            Assert.That(dawn.Light.PitchDegrees, Is.EqualTo(5f));
            Assert.That(dawn.Light.YawDegrees, Is.EqualTo(90f));
            Assert.That(dawn.Night, Is.False, "a keyframe without night is day");
            var dusk = spec.Keyframes[1];
            Assert.That(dusk.Hours, Is.EqualTo(19f));
            Assert.That(dusk.Light.Color, Is.EqualTo(new PaletteColor(0.2f, 0.3f, 0.8f)));
            Assert.That(dusk.Light.Intensity, Is.EqualTo(0.1f));
            Assert.That(dusk.Light.PitchDegrees, Is.EqualTo(12f));
            Assert.That(dusk.Light.YawDegrees, Is.EqualTo(270f));
            Assert.That(dusk.Night, Is.True);
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var spec = TimeOfDayJson.Parse("{}", _source);

            Assert.That(spec.DayLengthSeconds, Is.EqualTo(TimeOfDaySpec.DefaultDayLengthSeconds));
            Assert.That(spec.DayLengthSeconds, Is.EqualTo(1200f));
            Assert.That(spec.StartHours, Is.EqualTo(8f));
            Assert.That(spec.Paused, Is.False);
            Assert.That(spec.Keyframes, Is.SameAs(TimeOfDaySpec.DefaultKeyframes));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(TimeOfDayJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(TimeOfDayJson.KeyframeItemNames, Is.EqualTo(_expectedKeyframeItemNames));
            Assert.That(TimeOfDayJson.ResourcePath, Is.EqualTo("Tuning/time-of-day"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var dayLength = Reject("{\"dayLengthSeconds\": 0}");
            var start = Reject("{\"startHours\": 24}");
            var paused = Reject("{\"paused\": \"yes\"}");
            var unknown = Reject("{\"sunrise\": 6}");
            var empty = Reject("{\"keyframes\": []}");
            var twice = Reject("{\"keyframes\": [" + _dawn + ", " + _dawn + "]}");
            var hours = Reject("{\"keyframes\": [" + _dawn.Replace("6.5", "25", StringComparison.Ordinal) + "]}");
            var component = Reject("{\"keyframes\": [" + _dawn.Replace("[1, 0.6, 0.25]", "[1, 2, 0]", StringComparison.Ordinal) + "]}");
            var shortColor = Reject("{\"keyframes\": [" + _dawn.Replace("[1, 0.6, 0.25]", "[1, 0.6]", StringComparison.Ordinal) + "]}");
            var textColor = Reject("{\"keyframes\": [" + _dawn.Replace("[1, 0.6, 0.25]", "\"#ff9940\"", StringComparison.Ordinal) + "]}");
            var intensity = Reject("{\"keyframes\": [" + _dawn.Replace("0.4", "-1", StringComparison.Ordinal) + "]}");
            var pitch = Reject("{\"keyframes\": [" + _dawn.Replace("\"pitchDegrees\": 5", "\"pitchDegrees\": 91", StringComparison.Ordinal) + "]}");
            var night = Reject("{\"keyframes\": [" + _dusk.Replace("\"night\": true", "\"night\": 1", StringComparison.Ordinal) + "]}");
            var missing = Reject("{\"keyframes\": [{\"hours\": 1, \"color\": [1, 1, 1], \"intensity\": 1, \"pitchDegrees\": 45}]}");

            Assert.That(dayLength.Item, Is.EqualTo("dayLengthSeconds"));
            Assert.That(dayLength.InnerException, Is.InstanceOf<ArgumentException>());
            Assert.That(start.Item, Is.EqualTo("startHours"));
            Assert.That(paused.Item, Is.EqualTo("paused"));
            Assert.That(unknown.Item, Is.EqualTo("sunrise"));
            Assert.That(empty.Item, Is.EqualTo("keyframes"));
            Assert.That(twice.Item, Is.EqualTo("keyframes"));
            Assert.That(twice.Message, Does.Contain("hour 6.5"));
            Assert.That(hours.Item, Is.EqualTo("keyframes[0].hours"));
            Assert.That(component.Item, Is.EqualTo("keyframes[0].color[1]"));
            Assert.That(shortColor.Item, Is.EqualTo("keyframes[0].color"));
            Assert.That(textColor.Item, Is.EqualTo("keyframes[0].color"));
            Assert.That(intensity.Item, Is.EqualTo("keyframes[0].intensity"));
            Assert.That(pitch.Item, Is.EqualTo("keyframes[0].pitchDegrees"));
            Assert.That(night.Item, Is.EqualTo("keyframes[0].night"));
            Assert.That(missing.Item, Is.EqualTo("keyframes[0].yawDegrees"), "every light value is required");
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => TimeOfDayJson.Parse(json, _source));
        }
    }
}

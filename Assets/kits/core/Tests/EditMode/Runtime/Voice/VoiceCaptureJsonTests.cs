using System;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameKit.Runtime.Tests
{
    public sealed class VoiceCaptureJsonTests
    {
        [Test]
        public void AnEmptyObjectKeepsTheDefaults()
        {
            var spec = VoiceCaptureJson.Parse("{}", "test");

            Assert.That(spec.StartLevel, Is.EqualTo(VoiceCaptureSpec.DefaultStartLevel));
            Assert.That(spec.SilenceSeconds, Is.EqualTo(VoiceCaptureSpec.DefaultSilenceSeconds));
            Assert.That(spec.MaxSeconds, Is.EqualTo(VoiceCaptureSpec.DefaultMaxSeconds));
            Assert.That(spec.MinSeconds, Is.EqualTo(VoiceCaptureSpec.DefaultMinSeconds));
            Assert.That(spec.PreRollSeconds, Is.EqualTo(VoiceCaptureSpec.DefaultPreRollSeconds));
            Assert.That(spec.MaxQueued, Is.EqualTo(VoiceCaptureSpec.DefaultMaxQueued));
            Assert.That(spec.PushToTalkBinding, Is.EqualTo("<Keyboard>/v"));
        }

        [Test]
        public void EveryItemIsRead()
        {
            const string json = @"{
  ""startLevel"": 0.05,
  ""silenceSeconds"": 1.2,
  ""maxSeconds"": 8,
  ""minSeconds"": 0.5,
  ""preRollSeconds"": 0.2,
  ""maxQueued"": 3,
  ""pushToTalkBinding"": ""<Gamepad>/leftShoulder""
}";

            var spec = VoiceCaptureJson.Parse(json, "test");

            Assert.That(spec.StartLevel, Is.EqualTo(0.05f));
            Assert.That(spec.SilenceSeconds, Is.EqualTo(1.2f));
            Assert.That(spec.MaxSeconds, Is.EqualTo(8f));
            Assert.That(spec.MinSeconds, Is.EqualTo(0.5f));
            Assert.That(spec.PreRollSeconds, Is.EqualTo(0.2f));
            Assert.That(spec.MaxQueued, Is.EqualTo(3));
            Assert.That(spec.PushToTalkBinding, Is.EqualTo("<Gamepad>/leftShoulder"));
        }

        [TestCase("{\"maxSeconds\": 31}", "maxSeconds")]
        [TestCase("{\"startLevel\": 0}", "startLevel")]
        [TestCase("{\"minSeconds\": 20}", "minSeconds")]
        [TestCase("{\"maxQueued\": 0}", "maxQueued")]
        [TestCase("{\"silenceSeconds\": -1}", "silenceSeconds")]
        [TestCase("{\"pushToTalkBinding\": \" \"}", "pushToTalkBinding")]
        [TestCase("{\"unknown\": 1}", "unknown")]
        public void ABadValueNamesItsItem(string json, string item)
        {
            var error = Assert.Throws<TuningJsonException>(() => VoiceCaptureJson.Parse(json, "test"));

            Assert.That(error.Message, Does.Contain(item));
        }

        [Test]
        public void ABrokenTuningFallsBackToTheDefaultsWithAnError()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"^\[Voice\] .*maxSeconds.*using the built-in defaults$", RegexOptions.Singleline));

            var spec = VoiceCommandInput.ReadSpec("{\"maxSeconds\": 99}", "broken");

            Assert.That(spec, Is.SameAs(VoiceCaptureSpec.Default));
        }

        [Test]
        public void NoTuningIsTheDefaults()
        {
            Assert.That(VoiceCommandInput.ReadSpec(null, "none"), Is.SameAs(VoiceCaptureSpec.Default));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void TheSpecChecksItsValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceCaptureSpec(preRollSeconds: 20f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceCaptureSpec(maxSeconds: float.PositiveInfinity));
            Assert.Throws<ArgumentException>(() => new VoiceCaptureSpec(pushToTalkBinding: null));
        }
    }
}

using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class HitStopTests
    {
        private const string _json =
            "{\"reason\": \"impact\", \"strengths\": ["
            + "{\"id\": \"light\", \"seconds\": 0.05, \"scale\": 0.2},"
            + " {\"id\": \"heavy\", \"seconds\": 0.15, \"scale\": 0.03}]}";

        private const float _fixedDeltaTime = 0.02f;

        [TestCase("light", 0.2f, 0.05f)]
        [TestCase("heavy", 0.03f, 0.15f)]
        public void EachStrengthRequestsTheScaleAndSecondsOfTheJson(string strength, float scale, float seconds)
        {
            var arbitration = new TimeScaleArbitration();
            var hitStop = new HitStop(HitStopJson.Parse(_json, "hit-stop.json"), arbitration);

            var result = hitStop.Hit(strength, SlowMotion.On, false);

            Assert.That(result.Outcome, Is.EqualTo(HitStopOutcome.Requested));
            Assert.That(result.IsRequested, Is.True);
            Assert.That(result.StrengthId, Is.EqualTo(strength));
            Assert.That(result.Scale, Is.EqualTo(scale));
            Assert.That(result.Seconds, Is.EqualTo(seconds));
            Assert.That(result.Refusal, Is.EqualTo(TimeScaleRefusal.None));

            Assert.That(arbitration.Requests.Count, Is.EqualTo(1));
            Assert.That(arbitration.Requests[0].Reason, Is.EqualTo("impact"));
            Assert.That(arbitration.Requests[0].Scale, Is.EqualTo(scale));
            Assert.That(arbitration.Requests[0].RemainingSeconds, Is.EqualTo(seconds));
            Assert.That(arbitration.Scale, Is.EqualTo(scale));
        }

        [TestCase("light", 0.1f, 0.04f)]
        [TestCase("medium", 0.05f, 0.07f)]
        [TestCase("heavy", 0.02f, 0.12f)]
        public void TheDefaultSpecRequestsTheKitDefaults(string strength, float scale, float seconds)
        {
            var arbitration = new TimeScaleArbitration();
            var hitStop = new HitStop(HitStopSpec.Default, arbitration);

            hitStop.Hit(strength, SlowMotion.On, false);

            Assert.That(arbitration.Requests.Count, Is.EqualTo(1));
            Assert.That(arbitration.Requests[0].Reason, Is.EqualTo("hitStop"));
            Assert.That(arbitration.Requests[0].Scale, Is.EqualTo(scale));
            Assert.That(arbitration.Requests[0].RemainingSeconds, Is.EqualTo(seconds));
        }

        [Test]
        public void AShorterHitKeepsTheLongerOne()
        {
            var arbitration = new TimeScaleArbitration();
            var hitStop = new HitStop(HitStopJson.Parse(_json, "hit-stop.json"), arbitration);

            hitStop.Hit("heavy", SlowMotion.On, false);
            var shorter = hitStop.Hit("light", SlowMotion.On, false);

            Assert.That(shorter.Outcome, Is.EqualTo(HitStopOutcome.KeptLonger));
            Assert.That(shorter.IsRequested, Is.False);
            Assert.That(shorter.Scale, Is.EqualTo(0.2f));
            Assert.That(shorter.Seconds, Is.EqualTo(0.05f));
            Assert.That(arbitration.Requests.Count, Is.EqualTo(1));
            Assert.That(arbitration.Requests[0].Scale, Is.EqualTo(0.03f));
            Assert.That(arbitration.Requests[0].RemainingSeconds, Is.EqualTo(0.15f));
            Assert.That(hitStop.RemainingSeconds(), Is.EqualTo(0.15f));
        }

        [Test]
        public void ALongerHitReplacesTheShorterOne()
        {
            var arbitration = new TimeScaleArbitration();
            var hitStop = new HitStop(HitStopJson.Parse(_json, "hit-stop.json"), arbitration);

            hitStop.Hit("light", SlowMotion.On, false);
            var longer = hitStop.Hit("heavy", SlowMotion.On, false);

            Assert.That(longer.Outcome, Is.EqualTo(HitStopOutcome.Requested));
            Assert.That(arbitration.Requests.Count, Is.EqualTo(1));
            Assert.That(arbitration.Requests[0].Scale, Is.EqualTo(0.03f));
            Assert.That(arbitration.Requests[0].RemainingSeconds, Is.EqualTo(0.15f));
        }

        [Test]
        public void TheSameStrengthAgainKeepsTheRunningOneUntilItRunsShort()
        {
            var arbitration = new TimeScaleArbitration();
            var hitStop = new HitStop(HitStopJson.Parse(_json, "hit-stop.json"), arbitration);

            hitStop.Hit("light", SlowMotion.On, false);
            Assert.That(hitStop.Hit("light", SlowMotion.On, false).Outcome, Is.EqualTo(HitStopOutcome.KeptLonger));

            arbitration.Step(0.02f, false, 1f, _fixedDeltaTime, null, out _, out _);
            Assert.That(hitStop.RemainingSeconds(), Is.LessThan(0.05f));

            var again = hitStop.Hit("light", SlowMotion.On, false);

            Assert.That(again.Outcome, Is.EqualTo(HitStopOutcome.Requested));
            Assert.That(arbitration.Requests[0].RemainingSeconds, Is.EqualTo(0.05f));
        }

        [Test]
        public void AHeavyHitThatRanShortIsReplacedByALightOne()
        {
            var arbitration = new TimeScaleArbitration();
            var hitStop = new HitStop(HitStopJson.Parse(_json, "hit-stop.json"), arbitration);

            hitStop.Hit("heavy", SlowMotion.On, false);
            arbitration.Step(0.12f, false, 1f, _fixedDeltaTime, null, out _, out _);
            var light = hitStop.Hit("light", SlowMotion.On, false);

            Assert.That(light.Outcome, Is.EqualTo(HitStopOutcome.Requested));
            Assert.That(arbitration.Requests.Count, Is.EqualTo(1));
            Assert.That(arbitration.Requests[0].Scale, Is.EqualTo(0.2f));
            Assert.That(arbitration.Requests[0].RemainingSeconds, Is.EqualTo(0.05f));
        }

        [Test]
        public void AHitAfterTheLastOneExpiredIsRequestedAgain()
        {
            var arbitration = new TimeScaleArbitration();
            var hitStop = new HitStop(HitStopJson.Parse(_json, "hit-stop.json"), arbitration);

            hitStop.Hit("heavy", SlowMotion.On, false);
            arbitration.Step(0.2f, false, 1f, _fixedDeltaTime, null, out _, out _);
            Assert.That(arbitration.HasRequests, Is.False);
            Assert.That(hitStop.RemainingSeconds(), Is.EqualTo(0f));

            Assert.That(hitStop.Hit("light", SlowMotion.On, false).Outcome, Is.EqualTo(HitStopOutcome.Requested));
        }

        [Test]
        public void OtherReasonsDoNotCountAsTheRunningHitStop()
        {
            var arbitration = new TimeScaleArbitration();
            arbitration.Request("killCam", 0.5f, 5f);
            var hitStop = new HitStop(HitStopJson.Parse(_json, "hit-stop.json"), arbitration);

            var result = hitStop.Hit("light", SlowMotion.On, false);

            Assert.That(result.Outcome, Is.EqualTo(HitStopOutcome.Requested));
            Assert.That(arbitration.Requests.Count, Is.EqualTo(2));
            Assert.That(arbitration.Requests[0].Reason, Is.EqualTo("killCam"));
            Assert.That(arbitration.Requests[0].RemainingSeconds, Is.EqualTo(5f));
            Assert.That(arbitration.Scale, Is.EqualTo(0.2f));
        }

        [TestCase(SlowMotion.Off, false, TimeScaleRefusal.RuleOff)]
        [TestCase(SlowMotion.On, true, TimeScaleRefusal.NetworkSession)]
        [TestCase(SlowMotion.Off, true, TimeScaleRefusal.NetworkSession)]
        public void ARefusedHitReturnsTheReasonAndRequestsNothing(SlowMotion rule, bool networkSession, TimeScaleRefusal expected)
        {
            var arbitration = new TimeScaleArbitration();
            var hitStop = new HitStop(HitStopJson.Parse(_json, "hit-stop.json"), arbitration);

            var result = hitStop.Hit("heavy", rule, networkSession);

            Assert.That(result.Outcome, Is.EqualTo(HitStopOutcome.Refused));
            Assert.That(result.IsRequested, Is.False);
            Assert.That(result.Refusal, Is.EqualTo(expected));
            Assert.That(result.Refusal, Is.EqualTo(TimeScaleArbitration.Check(rule, networkSession)));
            Assert.That(result.StrengthId, Is.EqualTo("heavy"));
            Assert.That(result.Scale, Is.EqualTo(0.03f));
            Assert.That(result.Seconds, Is.EqualTo(0.15f));
            Assert.That(arbitration.HasRequests, Is.False);
        }

        [Test]
        public void ARefusedHitLeavesTheRunningOneAlone()
        {
            var arbitration = new TimeScaleArbitration();
            var hitStop = new HitStop(HitStopJson.Parse(_json, "hit-stop.json"), arbitration);

            hitStop.Hit("light", SlowMotion.On, false);
            hitStop.Hit("heavy", SlowMotion.Off, false);

            Assert.That(arbitration.Requests.Count, Is.EqualTo(1));
            Assert.That(arbitration.Requests[0].Scale, Is.EqualTo(0.2f));
            Assert.That(arbitration.Requests[0].RemainingSeconds, Is.EqualTo(0.05f));
        }

        [TestCase("missing")]
        [TestCase("Light")]
        [TestCase("")]
        [TestCase(null)]
        public void AnUnknownStrengthRequestsNothing(string strength)
        {
            var arbitration = new TimeScaleArbitration();
            var hitStop = new HitStop(HitStopJson.Parse(_json, "hit-stop.json"), arbitration);

            var result = hitStop.Hit(strength, SlowMotion.On, false);

            Assert.That(result.Outcome, Is.EqualTo(HitStopOutcome.UnknownStrength));
            Assert.That(result.StrengthId, Is.EqualTo(strength));
            Assert.That(result.Refusal, Is.EqualTo(TimeScaleRefusal.None));
            Assert.That(arbitration.HasRequests, Is.False);
        }

        [Test]
        public void TheLogLineNamesTheOutcome()
        {
            var arbitration = new TimeScaleArbitration();
            var hitStop = new HitStop(HitStopJson.Parse(_json, "hit-stop.json"), arbitration);

            var requested = hitStop.Hit("light", SlowMotion.On, false);
            var kept = hitStop.Hit("light", SlowMotion.On, false);
            var refused = hitStop.Hit("light", SlowMotion.Off, false);
            var unknown = hitStop.Hit("missing", SlowMotion.On, false);

            Assert.That(requested.ToString(), Is.EqualTo("[HitStop] requested strength=light scale=0.2 seconds=0.05"));
            Assert.That(kept.ToString(), Is.EqualTo("[HitStop] keptLonger strength=light scale=0.2 seconds=0.05"));
            Assert.That(refused.ToString(), Is.EqualTo("[HitStop] refused strength=light because=slowMotionOff"));
            Assert.That(unknown.ToString(), Is.EqualTo("[HitStop] unknownStrength strength=missing"));
        }

        [Test]
        public void TheHitStopNeedsASpecAndAnArbitration()
        {
            Assert.Throws<ArgumentNullException>(() => new HitStop(null, new TimeScaleArbitration()));
            Assert.Throws<ArgumentNullException>(() => new HitStop(HitStopSpec.Default, null));
        }
    }
}

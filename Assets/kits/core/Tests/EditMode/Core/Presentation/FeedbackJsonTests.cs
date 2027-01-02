using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class FeedbackJsonTests
    {
        private const string _source = "feedback.json";

        private static readonly string[] _expectedItemNames = { "feedbacks" };
        private static readonly string[] _expectedFeedbackItemNames = { "key", "hitStop", "rumble", "screenEffect", "sound" };
        private static readonly string[] _expectedRumbleItemNames = { "low", "high", "seconds" };

        [Test]
        public void ReadsARowWithEveryItem()
        {
            var spec = FeedbackJson.Parse(
                "{\"feedbacks\": [{\"key\": \" hit.heavy \", \"hitStop\": \" heavy \","
                + " \"rumble\": {\"low\": 0.5, \"high\": 0.25, \"seconds\": 0.2}, \"screenEffect\": \" hit \", \"sound\": \" hit.heavy \"}]}",
                _source);

            Assert.That(spec.Feedbacks.Count, Is.EqualTo(1));
            var heavy = spec.Feedbacks[0];
            Assert.That(heavy.Key, Is.EqualTo("hit.heavy"));
            Assert.That(heavy.HitStop, Is.EqualTo("heavy"));
            Assert.That(heavy.HasHitStop, Is.True);
            Assert.That(heavy.HasRumble, Is.True);
            Assert.That(heavy.Rumble.Value, Is.EqualTo(new RumblePulse(0.5f, 0.25f, 0.2f)));
            Assert.That(heavy.ScreenEffect, Is.EqualTo("hit"));
            Assert.That(heavy.HasScreenEffect, Is.True);
            Assert.That(heavy.Sound, Is.EqualTo("hit.heavy"));
            Assert.That(heavy.HasSound, Is.True);

            Assert.That(spec.Find("hit.heavy"), Is.SameAs(heavy));
            Assert.That(spec.Find("missing"), Is.Null);
            Assert.That(spec.Find(null), Is.Null);
        }

        [Test]
        public void LeftOutItemsPlayNothingForThem()
        {
            var spec = FeedbackJson.Parse(
                "{\"feedbacks\": ["
                + "{\"key\": \"step\"},"
                + " {\"key\": \"land\", \"rumble\": {\"low\": 0, \"high\": 0.4, \"seconds\": 0.1}},"
                + " {\"key\": \"pickup\", \"screenEffect\": \"flash\"},"
                + " {\"key\": \"parry\", \"hitStop\": \"light\"},"
                + " {\"key\": \"coin\", \"sound\": \"coin\"}]}",
                _source);

            var step = spec.Find("step");
            Assert.That(step.HitStop, Is.Null);
            Assert.That(step.Rumble, Is.Null);
            Assert.That(step.ScreenEffect, Is.Null);
            Assert.That(step.Sound, Is.Null);
            Assert.That(step.HasHitStop, Is.False);
            Assert.That(step.HasRumble, Is.False);
            Assert.That(step.HasScreenEffect, Is.False);
            Assert.That(step.HasSound, Is.False);

            var land = spec.Find("land");
            Assert.That(land.HasHitStop, Is.False);
            Assert.That(land.Rumble.Value, Is.EqualTo(new RumblePulse(0f, 0.4f, 0.1f)));
            Assert.That(land.HasScreenEffect, Is.False);

            var pickup = spec.Find("pickup");
            Assert.That(pickup.HasHitStop, Is.False);
            Assert.That(pickup.HasRumble, Is.False);
            Assert.That(pickup.ScreenEffect, Is.EqualTo("flash"));

            var parry = spec.Find("parry");
            Assert.That(parry.HitStop, Is.EqualTo("light"));
            Assert.That(parry.HasRumble, Is.False);
            Assert.That(parry.HasScreenEffect, Is.False);

            var coin = spec.Find("coin");
            Assert.That(coin.Sound, Is.EqualTo("coin"));
            Assert.That(coin.HasHitStop, Is.False);
            Assert.That(coin.HasRumble, Is.False);
            Assert.That(coin.HasScreenEffect, Is.False);
        }

        [Test]
        public void LeavingOutTheListPlaysNothing()
        {
            Assert.That(FeedbackJson.Parse("{}", _source).Feedbacks, Is.Empty);
            Assert.That(FeedbackJson.Parse("{\"feedbacks\": []}", _source).Feedbacks, Is.Empty);
            Assert.That(FeedbackSpec.Default.Feedbacks, Is.Empty);
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(FeedbackJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(FeedbackJson.FeedbackItemNames, Is.EqualTo(_expectedFeedbackItemNames));
            Assert.That(FeedbackJson.RumbleItemNames, Is.EqualTo(_expectedRumbleItemNames));
            Assert.That(FeedbackJson.ResourcePath, Is.EqualTo("Tuning/feedback"));
        }

        [Test]
        public void AKeyUsedTwiceNamesTheSecondKey()
        {
            var twice = Reject("{\"feedbacks\": [{\"key\": \"hit\"}, {\"key\": \"hit\", \"screenEffect\": \"hit\"}]}");
            var twiceWithSpaces = Reject("{\"feedbacks\": [{\"key\": \"hit\"}, {\"key\": \"step\"}, {\"key\": \" hit \"}]}");

            Assert.That(twice.Item, Is.EqualTo("feedbacks[1].key"));
            Assert.That(twiceWithSpaces.Item, Is.EqualTo("feedbacks[2].key"));
        }

        [Test]
        public void AnOutOfRangeValueNamesItsItem()
        {
            var lowAboveOne = Reject(RumbleRow("\"low\": 1.5, \"high\": 0.2, \"seconds\": 0.1"));
            var negativeHigh = Reject(RumbleRow("\"low\": 0.2, \"high\": -0.1, \"seconds\": 0.1"));
            var zeroSeconds = Reject(RumbleRow("\"low\": 0.2, \"high\": 0.2, \"seconds\": 0"));
            var negativeSeconds = Reject(RumbleRow("\"low\": 0.2, \"high\": 0.2, \"seconds\": -1"));

            Assert.That(lowAboveOne.Item, Is.EqualTo("feedbacks[0].rumble.low"));
            Assert.That(lowAboveOne.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(negativeHigh.Item, Is.EqualTo("feedbacks[0].rumble.high"));
            Assert.That(negativeHigh.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(zeroSeconds.Item, Is.EqualTo("feedbacks[0].rumble.seconds"));
            Assert.That(zeroSeconds.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(negativeSeconds.Item, Is.EqualTo("feedbacks[0].rumble.seconds"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var noKey = Reject("{\"feedbacks\": [{\"hitStop\": \"light\"}]}");
            var blankKey = Reject("{\"feedbacks\": [{\"key\": \" \"}]}");
            var numberKey = Reject("{\"feedbacks\": [{\"key\": 3}]}");
            var blankHitStop = Reject("{\"feedbacks\": [{\"key\": \"hit\", \"hitStop\": \" \"}]}");
            var nullHitStop = Reject("{\"feedbacks\": [{\"key\": \"hit\", \"hitStop\": null}]}");
            var blankScreenEffect = Reject("{\"feedbacks\": [{\"key\": \"hit\", \"screenEffect\": \"\"}]}");
            var numberScreenEffect = Reject("{\"feedbacks\": [{\"key\": \"hit\", \"screenEffect\": 1}]}");
            var rumbleNotObject = Reject("{\"feedbacks\": [{\"key\": \"hit\", \"rumble\": 0.5}]}");
            var noSeconds = Reject(RumbleRow("\"low\": 0.2, \"high\": 0.2"));
            var noLow = Reject(RumbleRow("\"high\": 0.2, \"seconds\": 0.1"));
            var textHigh = Reject(RumbleRow("\"low\": 0.2, \"high\": \"strong\", \"seconds\": 0.1"));
            var unknownRumble = Reject(RumbleRow("\"low\": 0.2, \"high\": 0.2, \"seconds\": 0.1, \"mid\": 0.3"));
            var blankSound = Reject("{\"feedbacks\": [{\"key\": \"hit\", \"sound\": \" \"}]}");
            var numberSound = Reject("{\"feedbacks\": [{\"key\": \"hit\", \"sound\": 2}]}");
            var unknownRow = Reject("{\"feedbacks\": [{\"key\": \"hit\", \"music\": \"hit\"}]}");
            var notAList = Reject("{\"feedbacks\": {}}");
            var unknownTop = Reject("{\"feedback\": []}");

            Assert.That(noKey.Item, Is.EqualTo("feedbacks[0].key"));
            Assert.That(blankKey.Item, Is.EqualTo("feedbacks[0].key"));
            Assert.That(numberKey.Item, Is.EqualTo("feedbacks[0].key"));
            Assert.That(blankHitStop.Item, Is.EqualTo("feedbacks[0].hitStop"));
            Assert.That(nullHitStop.Item, Is.EqualTo("feedbacks[0].hitStop"));
            Assert.That(blankScreenEffect.Item, Is.EqualTo("feedbacks[0].screenEffect"));
            Assert.That(numberScreenEffect.Item, Is.EqualTo("feedbacks[0].screenEffect"));
            Assert.That(rumbleNotObject.Item, Is.EqualTo("feedbacks[0].rumble"));
            Assert.That(noSeconds.Item, Is.EqualTo("feedbacks[0].rumble.seconds"));
            Assert.That(noLow.Item, Is.EqualTo("feedbacks[0].rumble.low"));
            Assert.That(textHigh.Item, Is.EqualTo("feedbacks[0].rumble.high"));
            Assert.That(unknownRumble.Item, Is.EqualTo("feedbacks[0].rumble.mid"));
            Assert.That(blankSound.Item, Is.EqualTo("feedbacks[0].sound"));
            Assert.That(numberSound.Item, Is.EqualTo("feedbacks[0].sound"));
            Assert.That(unknownRow.Item, Is.EqualTo("feedbacks[0].music"));
            Assert.That(notAList.Item, Is.EqualTo("feedbacks"));
            Assert.That(unknownTop.Item, Is.EqualTo("feedback"));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => FeedbackJson.Parse("{\"feedbacks\": [", _source));
            Assert.Throws<TuningJsonException>(() => FeedbackJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => FeedbackJson.Parse(null, _source));
        }

        [Test]
        public void TheSpecRefusesBadValues()
        {
            Assert.Throws<ArgumentException>(() => new FeedbackEntry(null));
            Assert.Throws<ArgumentException>(() => new FeedbackEntry(" "));
            Assert.Throws<ArgumentException>(() => new FeedbackEntry("hit", hitStop: " "));
            Assert.Throws<ArgumentException>(() => new FeedbackEntry("hit", screenEffect: string.Empty));
            Assert.Throws<ArgumentException>(() => new FeedbackEntry("hit", sound: " "));
            Assert.Throws<ArgumentException>(() => new FeedbackSpec(new FeedbackEntry[] { null }));
            Assert.Throws<ArgumentException>(() => new FeedbackSpec(new[]
            {
                new FeedbackEntry("hit"),
                new FeedbackEntry(" hit ", screenEffect: "hit"),
            }));
        }

        private static string RumbleRow(string rumble)
        {
            return "{\"feedbacks\": [{\"key\": \"hit\", \"rumble\": {" + rumble + "}}]}";
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => FeedbackJson.Parse(json, _source));
        }
    }
}

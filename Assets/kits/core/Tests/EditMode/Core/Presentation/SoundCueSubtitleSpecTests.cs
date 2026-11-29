using System;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SoundCueSubtitleSpecTests
    {
        private const string _source = "sound-cue-subtitles.json";

        private static readonly string[] _expectedItemNames = { "kinds", "farDistance", "farTextKey", "directionTextKeyPrefix" };
        private static readonly string[] _expectedKindItemNames = { "id", "textKey" };

        private static readonly string[] _expectedFarKeys = { "subtitle.kind.Gunshot", "subtitle.direction.BackLeft", "subtitle.far" };
        private static readonly string[] _expectedNearKeys = { "subtitle.kind.Footstep", "subtitle.direction.Front" };
        private static readonly string[] _expectedAboveKeys = { "subtitle.kind.Footstep", "subtitle.far" };
        private static readonly string[] _expectedOwnKeys = { "subtitle.kind.Gunshot" };
        private static readonly string[] _expectedConfiguredKeys = { "shot", "dir.Right", "distant" };
        private static readonly string[] _expectedConfiguredKindIds = { "gunshot", "clatter" };
        private static readonly string[] _expectedUsedKeys =
        {
            "subtitle.kind.Gunshot",
            "subtitle.kind.Footstep",
            "subtitle.direction.Front",
            "subtitle.direction.FrontRight",
            "subtitle.direction.Right",
            "subtitle.direction.BackRight",
            "subtitle.direction.Back",
            "subtitle.direction.BackLeft",
            "subtitle.direction.Left",
            "subtitle.direction.FrontLeft",
            "subtitle.far",
        };

        private static readonly SoundCueSubtitleSpec _spec = new SoundCueSubtitleSpec(new[]
        {
            new SoundCueSubtitleKind("gunshot", "subtitle.kind.Gunshot"),
            new SoundCueSubtitleKind("footstep", "subtitle.kind.Footstep"),
        });

        [Test]
        public void TheDefaultsKeepTheShooterKitKeysAndDistanceButNoKinds()
        {
            var spec = SoundCueSubtitleSpec.Default;

            Assert.That(spec.Kinds, Is.Empty);
            Assert.That(spec.FarDistance, Is.EqualTo(40f));
            Assert.That(spec.FarTextKey, Is.EqualTo("subtitle.far"));
            Assert.That(spec.DirectionTextKeyPrefix, Is.EqualTo("subtitle.direction."));
        }

        [Test]
        public void AKindIsFoundByItsId()
        {
            Assert.That(_spec.FindKind("gunshot").TextKey, Is.EqualTo("subtitle.kind.Gunshot"));
            Assert.That(_spec.FindKind("Gunshot"), Is.Null);
            Assert.That(_spec.FindKind("clatter"), Is.Null);
            Assert.That(_spec.FindKind(null), Is.Null);
        }

        [TestCase(SoundCueDirection.Front, "subtitle.direction.Front")]
        [TestCase(SoundCueDirection.FrontRight, "subtitle.direction.FrontRight")]
        [TestCase(SoundCueDirection.Right, "subtitle.direction.Right")]
        [TestCase(SoundCueDirection.BackRight, "subtitle.direction.BackRight")]
        [TestCase(SoundCueDirection.Back, "subtitle.direction.Back")]
        [TestCase(SoundCueDirection.BackLeft, "subtitle.direction.BackLeft")]
        [TestCase(SoundCueDirection.Left, "subtitle.direction.Left")]
        [TestCase(SoundCueDirection.FrontLeft, "subtitle.direction.FrontLeft")]
        public void EachDirectionHasItsKey(SoundCueDirection direction, string expected)
        {
            Assert.That(_spec.DirectionTextKey(direction), Is.EqualTo(expected));
        }

        [Test]
        public void NoDirectionHasNoKey()
        {
            Assert.That(_spec.DirectionTextKey(SoundCueDirection.None), Is.Null);
            Assert.Throws<ArgumentOutOfRangeException>(() => _spec.DirectionTextKey((SoundCueDirection)99));
        }

        [Test]
        public void TheKeysListTheKindThenTheDirectionThenFar()
        {
            Assert.That(_spec.TryTextKeys(new SoundCue("gunshot", SoundCueDirection.BackLeft, 55f), out var far), Is.True);
            Assert.That(far, Is.EqualTo(_expectedFarKeys));

            Assert.That(_spec.TryTextKeys(new SoundCue("footstep", SoundCueDirection.Front, 39.9f), out var near), Is.True);
            Assert.That(near, Is.EqualTo(_expectedNearKeys));

            Assert.That(_spec.TryTextKeys(new SoundCue("footstep", SoundCueDirection.None, 40f), out var above), Is.True);
            Assert.That(above, Is.EqualTo(_expectedAboveKeys));

            Assert.That(_spec.TryTextKeys(SoundCue.Unlocated("gunshot"), out var own), Is.True);
            Assert.That(own, Is.EqualTo(_expectedOwnKeys));
        }

        [Test]
        public void AKindMissingFromTheDataHasNoKeys()
        {
            Assert.That(_spec.TryTextKeys(new SoundCue("clatter", SoundCueDirection.Front, 1f), out var keys), Is.False);
            Assert.That(keys, Is.Empty);
            Assert.That(SoundCueSubtitleSpec.Default.TryTextKeys(SoundCue.Unlocated("gunshot"), out _), Is.False);
            Assert.That(_spec.TryTextKeys(default, out _), Is.False);
        }

        [Test]
        public void TheConfiguredFarDistanceAndKeysAreUsed()
        {
            var spec = new SoundCueSubtitleSpec(
                new[] { new SoundCueSubtitleKind("gunshot", "shot") }, farDistance: 10f, farTextKey: "distant", directionTextKeyPrefix: "dir.");

            Assert.That(spec.TryTextKeys(new SoundCue("gunshot", SoundCueDirection.Right, 10f), out var keys), Is.True);
            Assert.That(keys, Is.EqualTo(_expectedConfiguredKeys));
        }

        [Test]
        public void TheUsedKeysCoverEveryKindDirectionAndFar()
        {
            var keys = _spec.UsedTextKeys().ToArray();

            Assert.That(keys, Is.EqualTo(_expectedUsedKeys));
        }

        [Test]
        public void TheSpecRefusesBadValues()
        {
            Assert.Throws<ArgumentException>(() => new SoundCueSubtitleKind(null, "key"));
            Assert.Throws<ArgumentException>(() => new SoundCueSubtitleKind("gunshot", " "));
            Assert.Throws<ArgumentException>(() => new SoundCueSubtitleSpec(new SoundCueSubtitleKind[] { null }));
            Assert.Throws<ArgumentException>(() => new SoundCueSubtitleSpec(new[]
            {
                new SoundCueSubtitleKind("gunshot", "a"),
                new SoundCueSubtitleKind(" gunshot ", "b"),
            }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoundCueSubtitleSpec(farDistance: 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoundCueSubtitleSpec(farDistance: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoundCueSubtitleSpec(farDistance: float.PositiveInfinity));
            Assert.Throws<ArgumentException>(() => new SoundCueSubtitleSpec(farTextKey: string.Empty));
            Assert.Throws<ArgumentException>(() => new SoundCueSubtitleSpec(directionTextKeyPrefix: null));
        }

        [Test]
        public void TheJsonReadsEveryItem()
        {
            var spec = SoundCueSubtitleJson.Parse(
                "{\"kinds\": [{\"id\": \"gunshot\", \"textKey\": \"subtitle.kind.Gunshot\"}, {\"id\": \" clatter \", \"textKey\": \"clatter.text\"}],"
                + " \"farDistance\": 25, \"farTextKey\": \"far.text\", \"directionTextKeyPrefix\": \"dir.\"}",
                _source);

            Assert.That(spec.Kinds.Select(k => k.Id), Is.EqualTo(_expectedConfiguredKindIds));
            Assert.That(spec.FindKind("clatter").TextKey, Is.EqualTo("clatter.text"));
            Assert.That(spec.FarDistance, Is.EqualTo(25f));
            Assert.That(spec.FarTextKey, Is.EqualTo("far.text"));
            Assert.That(spec.DirectionTextKeyPrefix, Is.EqualTo("dir."));
        }

        [Test]
        public void TheJsonLeavesOutItemsToTheDefaults()
        {
            var empty = SoundCueSubtitleJson.Parse("{}", _source);

            Assert.That(empty.Kinds, Is.Empty);
            Assert.That(empty.FarDistance, Is.EqualTo(40f));
            Assert.That(empty.FarTextKey, Is.EqualTo("subtitle.far"));
            Assert.That(empty.DirectionTextKeyPrefix, Is.EqualTo("subtitle.direction."));
        }

        [Test]
        public void TheJsonItemNamesAreTheConstructorArguments()
        {
            Assert.That(SoundCueSubtitleJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(SoundCueSubtitleJson.KindItemNames, Is.EqualTo(_expectedKindItemNames));
            Assert.That(SoundCueSubtitleJson.ResourcePath, Is.EqualTo("Tuning/sound-cue-subtitles"));
        }

        [Test]
        public void ABadJsonValueNamesItsItem()
        {
            Assert.That(Reject("{\"kinds\": [{\"textKey\": \"a\"}]}").Item, Is.EqualTo("kinds[0].id"));
            Assert.That(Reject("{\"kinds\": [{\"id\": \"gunshot\"}]}").Item, Is.EqualTo("kinds[0].textKey"));
            Assert.That(Reject("{\"kinds\": [{\"id\": \"gunshot\", \"textKey\": \" \"}]}").Item, Is.EqualTo("kinds[0].textKey"));
            Assert.That(Reject("{\"kinds\": [{\"id\": \"gunshot\", \"textKey\": \"a\", \"volume\": 1}]}").Item, Is.EqualTo("kinds[0].volume"));
            Assert.That(
                Reject("{\"kinds\": [{\"id\": \"gunshot\", \"textKey\": \"a\"}, {\"id\": \"gunshot\", \"textKey\": \"b\"}]}").Item,
                Is.EqualTo("kinds"));
            Assert.That(Reject("{\"kinds\": {}}").Item, Is.EqualTo("kinds"));
            Assert.That(Reject("{\"farDistance\": 0}").Item, Is.EqualTo("farDistance"));
            Assert.That(Reject("{\"farDistance\": \"far\"}").Item, Is.EqualTo("farDistance"));
            Assert.That(Reject("{\"farTextKey\": \" \"}").Item, Is.EqualTo("farTextKey"));
            Assert.That(Reject("{\"directionTextKeyPrefix\": 3}").Item, Is.EqualTo("directionTextKeyPrefix"));
            Assert.That(Reject("{\"far\": 3}").Item, Is.EqualTo("far"));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => SoundCueSubtitleJson.Parse("{\"kinds\": [", _source));
            Assert.Throws<TuningJsonException>(() => SoundCueSubtitleJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => SoundCueSubtitleJson.Parse(null, _source));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => SoundCueSubtitleJson.Parse(json, _source));
        }
    }
}

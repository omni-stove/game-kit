using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SoundJsonTests
    {
        private const string _source = "sounds.json";

        private static readonly string[] _expectedItemNames = { "maxVoices", "sounds" };
        private static readonly string[] _expectedSoundItemNames =
        {
            "key", "clips", "volume", "volumeJitter", "pitchJitter", "maxVoices", "minIntervalSeconds", "priority",
        };

        private static readonly string[] _hitClips = { "hit.a", "hit.b" };
        private static readonly string[] _coinClips = { "coin" };
        private static readonly string[] _repeatedClips = { "a", "a" };

        [Test]
        public void ReadsARowWithEveryItem()
        {
            var spec = SoundJson.Parse(
                "{\"maxVoices\": 12, \"sounds\": [{\"key\": \" hit \", \"clips\": [\" hit.a \", \"hit.b\"], \"volume\": 0.8,"
                + " \"volumeJitter\": 0.2, \"pitchJitter\": 0.1, \"maxVoices\": 3, \"minIntervalSeconds\": 0.05, \"priority\": 5}]}",
                _source);

            Assert.That(spec.MaxVoices, Is.EqualTo(12));
            Assert.That(spec.Sounds.Count, Is.EqualTo(1));
            var hit = spec.Find("hit");
            Assert.That(hit.Key, Is.EqualTo("hit"));
            Assert.That(hit.Clips, Is.EqualTo(_hitClips));
            Assert.That(hit.Volume, Is.EqualTo(0.8f));
            Assert.That(hit.VolumeJitter, Is.EqualTo(0.2f));
            Assert.That(hit.PitchJitter, Is.EqualTo(0.1f));
            Assert.That(hit.MaxVoices, Is.EqualTo(3));
            Assert.That(hit.HasVoiceLimit, Is.True);
            Assert.That(hit.MinIntervalSeconds, Is.EqualTo(0.05f));
            Assert.That(hit.Priority, Is.EqualTo(5));
            Assert.That(spec.Find("missing"), Is.Null);
            Assert.That(spec.Find(null), Is.Null);
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var spec = SoundJson.Parse("{\"sounds\": [{\"key\": \"coin\"}]}", _source);

            Assert.That(spec.MaxVoices, Is.EqualTo(SoundSpec.DefaultMaxVoices));
            var coin = spec.Find("coin");
            Assert.That(coin.Clips, Is.EqualTo(_coinClips), "the key is the clip id when clips is left out");
            Assert.That(coin.Volume, Is.EqualTo(1f));
            Assert.That(coin.VolumeJitter, Is.Zero);
            Assert.That(coin.PitchJitter, Is.Zero);
            Assert.That(coin.MaxVoices, Is.EqualTo(SoundEntry.NoVoiceLimit));
            Assert.That(coin.HasVoiceLimit, Is.False);
            Assert.That(coin.MinIntervalSeconds, Is.Zero);
            Assert.That(coin.Priority, Is.Zero);
        }

        [Test]
        public void AnEmptyClipListPlaysNothingForTheKey()
        {
            var spec = SoundJson.Parse("{\"sounds\": [{\"key\": \"mute\", \"clips\": []}]}", _source);

            Assert.That(spec.Find("mute").Clips, Is.Empty);
        }

        [Test]
        public void LeavingOutTheListHasNoRow()
        {
            Assert.That(SoundJson.Parse("{}", _source).Sounds, Is.Empty);
            Assert.That(SoundJson.Parse("{\"sounds\": []}", _source).Sounds, Is.Empty);
            Assert.That(SoundSpec.Default.Sounds, Is.Empty);
            Assert.That(SoundSpec.Default.MaxVoices, Is.EqualTo(24));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(SoundJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(SoundJson.SoundItemNames, Is.EqualTo(_expectedSoundItemNames));
            Assert.That(SoundJson.ResourcePath, Is.EqualTo("Tuning/sounds"));
        }

        [Test]
        public void AKeyUsedTwiceNamesTheSecondKey()
        {
            var twice = Reject("{\"sounds\": [{\"key\": \"hit\"}, {\"key\": \" hit \"}]}");

            Assert.That(twice.Item, Is.EqualTo("sounds[1].key"));
        }

        [Test]
        public void AnOutOfRangeValueNamesItsItem()
        {
            Assert.That(Reject("{\"maxVoices\": 0}").Item, Is.EqualTo("maxVoices"));
            Assert.That(Reject("{\"maxVoices\": 129}").Item, Is.EqualTo("maxVoices"));
            Assert.That(Reject(Row("\"volume\": 1.5")).Item, Is.EqualTo("sounds[0].volume"));
            Assert.That(Reject(Row("\"volume\": -0.1")).Item, Is.EqualTo("sounds[0].volume"));
            Assert.That(Reject(Row("\"volumeJitter\": 2")).Item, Is.EqualTo("sounds[0].volumeJitter"));
            Assert.That(Reject(Row("\"pitchJitter\": 0.6")).Item, Is.EqualTo("sounds[0].pitchJitter"));
            Assert.That(Reject(Row("\"pitchJitter\": -0.1")).Item, Is.EqualTo("sounds[0].pitchJitter"));
            Assert.That(Reject(Row("\"maxVoices\": -1")).Item, Is.EqualTo("sounds[0].maxVoices"));
            Assert.That(Reject(Row("\"minIntervalSeconds\": -0.1")).Item, Is.EqualTo("sounds[0].minIntervalSeconds"));
            Assert.That(Reject(Row("\"volume\": 1.5")).InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            Assert.That(Reject("{\"sounds\": [{\"clips\": [\"a\"]}]}").Item, Is.EqualTo("sounds[0].key"));
            Assert.That(Reject("{\"sounds\": [{\"key\": \" \"}]}").Item, Is.EqualTo("sounds[0].key"));
            Assert.That(Reject(Row("\"clips\": [\"a\", \" a \"]")).Item, Is.EqualTo("sounds[0].clips"));
            Assert.That(Reject(Row("\"clips\": [\" \"]")).Item, Is.EqualTo("sounds[0].clips"));
            Assert.That(Reject(Row("\"clips\": [1]")).Item, Is.EqualTo("sounds[0].clips[0]"));
            Assert.That(Reject(Row("\"clips\": \"a\"")).Item, Is.EqualTo("sounds[0].clips"));
            Assert.That(Reject(Row("\"priority\": \"high\"")).Item, Is.EqualTo("sounds[0].priority"));
            Assert.That(Reject(Row("\"volme\": 1")).Item, Is.EqualTo("sounds[0].volme"));
            Assert.That(Reject("{\"sounds\": {}}").Item, Is.EqualTo("sounds"));
            Assert.That(Reject("{\"sound\": []}").Item, Is.EqualTo("sound"));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => SoundJson.Parse("{\"sounds\": [", _source));
            Assert.Throws<TuningJsonException>(() => SoundJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => SoundJson.Parse(null, _source));
        }

        [Test]
        public void TheSpecRefusesBadValues()
        {
            Assert.Throws<ArgumentException>(() => new SoundEntry(null));
            Assert.Throws<ArgumentException>(() => new SoundEntry("hit", _repeatedClips));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoundEntry("hit", volume: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoundEntry("hit", minIntervalSeconds: float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoundSpec(0));
            Assert.Throws<ArgumentException>(() => new SoundSpec(sounds: new SoundEntry[] { null }));
            Assert.Throws<ArgumentException>(() => new SoundSpec(sounds: new[] { new SoundEntry("hit"), new SoundEntry(" hit ") }));
        }

        private static string Row(string items)
        {
            return "{\"sounds\": [{\"key\": \"hit\", " + items + "}]}";
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => SoundJson.Parse(json, _source));
        }
    }
}

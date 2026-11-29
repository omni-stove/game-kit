using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class VolumeSettingsTests
    {
        private const string _defaultJson =
            "{\"version\":1,\"masterVolume\":100,\"masterMuted\":false,\"effectsVolume\":100,\"effectsMuted\":false,"
            + "\"musicVolume\":100,\"musicMuted\":false,\"voiceVolume\":100,\"voiceMuted\":false}";

        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly VolumeChannel[] _everyChannel =
        {
            VolumeChannel.Master, VolumeChannel.Effects, VolumeChannel.Music, VolumeChannel.Voice,
        };

        private static readonly string[] _clampedProblems =
        {
            "'masterVolume' 150 is outside 0 to 100; using 100",
            "'effectsVolume' -20 is outside 0 to 100; using 0",
        };

        private static readonly string[] _rootProblems = { "the root must be an object" };

        private static readonly VolumeSettings _chosen = VolumeSettings.Default
            .WithVolume(VolumeChannel.Master, 80)
            .WithVolume(VolumeChannel.Effects, 35)
            .WithMuted(VolumeChannel.Music, true)
            .WithVolume(VolumeChannel.Voice, 0);

        [Test]
        public void TheDefaultPlaysEveryChannelAtFullVolumeUnmuted()
        {
            foreach (var channel in _everyChannel)
            {
                Assert.That(VolumeSettings.Default.VolumePercent(channel), Is.EqualTo(100), channel.ToString());
                Assert.That(VolumeSettings.Default.Volume(channel), Is.EqualTo(1f), channel.ToString());
                Assert.That(VolumeSettings.Default.IsMuted(channel), Is.False, channel.ToString());
                Assert.That(VolumeSettings.Default.Level(channel), Is.EqualTo(1f), channel.ToString());
                Assert.That(VolumeSettings.Default.Decibels(channel), Is.EqualTo(0f), channel.ToString());
            }

            Assert.That(VolumeSettings.DefaultVolumePercent, Is.EqualTo(100));
            Assert.That(VolumeSettings.VolumeRange.Min, Is.EqualTo(0));
            Assert.That(VolumeSettings.VolumeRange.Max, Is.EqualTo(100));
            Assert.That(VolumeSettings.VolumeRange.Default, Is.EqualTo(100));
            Assert.That(VolumeSettings.Channels, Is.EqualTo(_everyChannel));
        }

        [Test]
        public void TheNamedVolumesReadTheirOwnChannel()
        {
            Assert.That(_chosen.MasterVolume, Is.EqualTo(0.8f).Within(1e-6f));
            Assert.That(_chosen.EffectsVolume, Is.EqualTo(0.35f).Within(1e-6f));
            Assert.That(_chosen.MusicVolume, Is.EqualTo(1f));
            Assert.That(_chosen.VoiceVolume, Is.EqualTo(0f));
        }

        [Test]
        public void TheWithMethodsChangeOnlyTheirChannel()
        {
            var settings = VolumeSettings.Default.WithVolume(VolumeChannel.Music, 40).WithMuted(VolumeChannel.Voice, true);

            Assert.That(settings.VolumePercent(VolumeChannel.Music), Is.EqualTo(40));
            Assert.That(settings.IsMuted(VolumeChannel.Voice), Is.True);
            Assert.That(settings.VolumePercent(VolumeChannel.Master), Is.EqualTo(100));
            Assert.That(settings.VolumePercent(VolumeChannel.Effects), Is.EqualTo(100));
            Assert.That(settings.VolumePercent(VolumeChannel.Voice), Is.EqualTo(100));
            Assert.That(settings.IsMuted(VolumeChannel.Music), Is.False);
            Assert.That(settings.WithVolume(VolumeChannel.Music, 40), Is.SameAs(settings), "an unchanged value keeps the same object");
            Assert.That(settings.WithMuted(VolumeChannel.Voice, true), Is.SameAs(settings), "an unchanged value keeps the same object");
            Assert.That(VolumeSettings.Default.ToJson(), Is.EqualTo(_defaultJson), "the default is not changed");
        }

        [TestCase(-1)]
        [TestCase(101)]
        public void AVolumeOutsideZeroToAHundredIsRejected(int percent)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => VolumeSettings.Default.WithVolume(VolumeChannel.Effects, percent));
        }

        [Test]
        public void AnUnknownChannelIsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => VolumeSettings.Default.Volume((VolumeChannel)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => VolumeSettings.Default.WithMuted((VolumeChannel)99, true));
        }

        [Test]
        public void MutingSilencesTheChannelButKeepsItsVolume()
        {
            var muted = VolumeSettings.Default.WithVolume(VolumeChannel.Effects, 60).WithMuted(VolumeChannel.Effects, true);

            Assert.That(muted.Volume(VolumeChannel.Effects), Is.EqualTo(0.6f).Within(1e-6f));
            Assert.That(muted.Level(VolumeChannel.Effects), Is.EqualTo(0f));
            Assert.That(muted.Decibels(VolumeChannel.Effects), Is.EqualTo(VolumeSettings.MinDecibels));
            Assert.That(muted.WithMuted(VolumeChannel.Effects, false).Level(VolumeChannel.Effects), Is.EqualTo(0.6f).Within(1e-6f));
        }

        [Test]
        public void TheMasterVolumeIsNotMultipliedIntoTheOtherChannels()
        {
            var settings = VolumeSettings.Default.WithVolume(VolumeChannel.Master, 50).WithMuted(VolumeChannel.Master, true);

            Assert.That(settings.Level(VolumeChannel.Master), Is.EqualTo(0f));
            Assert.That(settings.Level(VolumeChannel.Music), Is.EqualTo(1f));
            Assert.That(settings.Decibels(VolumeChannel.Music), Is.EqualTo(0f));
        }

        [Test]
        public void ZeroAndMutedAreMinusEightyDecibels()
        {
            var silent = VolumeSettings.Default.WithVolume(VolumeChannel.Voice, 0).WithMuted(VolumeChannel.Master, true);

            Assert.That(VolumeSettings.MinDecibels, Is.EqualTo(-80f));
            Assert.That(silent.Decibels(VolumeChannel.Voice), Is.EqualTo(-80f));
            Assert.That(silent.Decibels(VolumeChannel.Master), Is.EqualTo(-80f));
        }

        [TestCase(1f, 0f)]
        [TestCase(0.5f, -6.0206f)]
        [TestCase(0.1f, -20f)]
        [TestCase(0.01f, -40f)]
        [TestCase(0.0001f, -80f)]
        [TestCase(0.00001f, -80f)]
        [TestCase(0f, -80f)]
        [TestCase(-1f, -80f)]
        [TestCase(10f, 20f)]
        [TestCase(100f, 20f)]
        public void AVolumeTurnsIntoDecibelsWithinTheMixerRange(float volume, float decibels)
        {
            Assert.That(VolumeSettings.ToDecibels(volume), Is.EqualTo(decibels).Within(1e-3f));
        }

        [Test]
        public void NotANumberIsSilent()
        {
            Assert.That(VolumeSettings.ToDecibels(float.NaN), Is.EqualTo(-80f));
            Assert.That(VolumeSettings.ToDecibels(float.PositiveInfinity), Is.EqualTo(20f));
        }

        [Test]
        public void TheDefaultWritesEveryChannel()
        {
            Assert.That(VolumeSettings.Default.ToJson(), Is.EqualTo(_defaultJson));
            Assert.That(VolumeSettings.Default.ToString(), Is.EqualTo(_defaultJson));
        }

        [Test]
        public void JsonRoundTrips()
        {
            var json = _chosen.ToJson();
            var read = VolumeSettings.FromJson(json, out var problems);

            Assert.That(
                json,
                Is.EqualTo(
                    "{\"version\":1,\"masterVolume\":80,\"masterMuted\":false,\"effectsVolume\":35,\"effectsMuted\":false,"
                    + "\"musicVolume\":100,\"musicMuted\":true,\"voiceVolume\":0,\"voiceMuted\":false}"));
            Assert.That(read, Is.EqualTo(_chosen));
            Assert.That(read.GetHashCode(), Is.EqualTo(_chosen.GetHashCode()));
            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void AVolumeOutOfRangeIsClampedToTheNearestEndWithAProblem()
        {
            var read = VolumeSettings.FromJson(_defaultJson.Replace("\"masterVolume\":100", "\"masterVolume\":150").Replace("\"effectsVolume\":100", "\"effectsVolume\":-20"), out var problems);

            Assert.That(read.VolumePercent(VolumeChannel.Master), Is.EqualTo(100));
            Assert.That(read.VolumePercent(VolumeChannel.Effects), Is.EqualTo(0));
            Assert.That(read.VolumePercent(VolumeChannel.Music), Is.EqualTo(100));
            Assert.That(problems, Is.EqualTo(_clampedProblems));
        }

        [Test]
        public void AMissingValueUsesTheGivenDefaultWithAProblem()
        {
            var gameDefaults = VolumeSettings.Default.WithVolume(VolumeChannel.Music, 40).WithMuted(VolumeChannel.Voice, true);
            var json = "{\"version\":1,\"masterVolume\":70,\"masterMuted\":false,\"effectsVolume\":100,\"effectsMuted\":false,"
                + "\"musicMuted\":false,\"voiceVolume\":100}";

            var read = VolumeSettings.FromJson(json, gameDefaults, out var problems);

            Assert.That(read.VolumePercent(VolumeChannel.Master), Is.EqualTo(70));
            Assert.That(read.VolumePercent(VolumeChannel.Music), Is.EqualTo(40));
            Assert.That(read.IsMuted(VolumeChannel.Voice), Is.True);
            Assert.That(problems, Is.EqualTo(new List<string> { "missing 'musicVolume'", "missing 'voiceMuted'" }));
        }

        [Test]
        public void AWrongTypeKeepsTheDefaultForThatValueOnly()
        {
            var json = _defaultJson.Replace("\"masterMuted\":false", "\"masterMuted\":\"yes\"").Replace("\"voiceVolume\":100", "\"voiceVolume\":\"loud\"");
            var defaults = VolumeSettings.Default.WithVolume(VolumeChannel.Voice, 25);

            var read = VolumeSettings.FromJson(json, defaults, out var problems);

            Assert.That(read.IsMuted(VolumeChannel.Master), Is.False);
            Assert.That(read.VolumePercent(VolumeChannel.Voice), Is.EqualTo(25));
            Assert.That(
                problems,
                Is.EqualTo(new List<string>
                {
                    "'masterMuted' must be true or false but was \"yes\"",
                    "'voiceVolume' must be an integer but was \"loud\"",
                }));
        }

        [Test]
        public void AnUnknownKeyIsReportedAndTheRestIsRead()
        {
            var json = _defaultJson.Replace("}", ",\"ambientVolume\":30}").Replace("\"musicVolume\":100", "\"musicVolume\":55");

            var read = VolumeSettings.FromJson(json, out var problems);

            Assert.That(read.VolumePercent(VolumeChannel.Music), Is.EqualTo(55));
            Assert.That(problems, Is.EqualTo(new List<string> { "ignored unknown key 'ambientVolume'" }));
        }

        [TestCase("{\"masterVolume\":10}", "missing 'version'")]
        [TestCase("{\"version\":2,\"masterVolume\":10}", "unsupported version 2 (expected 1 to 1)")]
        [TestCase("{\"version\":0,\"masterVolume\":10}", "unsupported version 0 (expected 1 to 1)")]
        [TestCase("{\"version\":\"1\",\"masterVolume\":10}", "unsupported version \"1\" (expected 1 to 1)")]
        public void AnUnreadableVersionUsesTheDefaultsWithoutReadingTheRest(string json, string problem)
        {
            var defaults = VolumeSettings.Default.WithVolume(VolumeChannel.Effects, 20);

            var read = VolumeSettings.FromJson(json, defaults, out var problems);

            Assert.That(read, Is.SameAs(defaults));
            Assert.That(problems, Is.EqualTo(new List<string> { problem }));
        }

        [Test]
        public void ARootThatIsNotAnObjectUsesTheDefaults()
        {
            var read = VolumeSettings.FromJson("[1,2]", out var problems);

            Assert.That(read, Is.SameAs(VolumeSettings.Default));
            Assert.That(problems, Is.EqualTo(_rootProblems));
        }

        [Test]
        public void BrokenJsonUsesTheDefaults()
        {
            var read = VolumeSettings.FromJson("{not json", out var problems);

            Assert.That(read, Is.SameAs(VolumeSettings.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith("not valid JSON: "));
        }

        [Test]
        public void EqualSettingsHaveTheSameHash()
        {
            var copy = VolumeSettings.Default
                .WithVolume(VolumeChannel.Master, 80)
                .WithVolume(VolumeChannel.Effects, 35)
                .WithMuted(VolumeChannel.Music, true)
                .WithVolume(VolumeChannel.Voice, 0);

            Assert.That(copy, Is.EqualTo(_chosen));
            Assert.That(copy.GetHashCode(), Is.EqualTo(_chosen.GetHashCode()));
            Assert.That(copy.WithMuted(VolumeChannel.Music, false), Is.Not.EqualTo(_chosen));
            Assert.That(_chosen.Equals(null), Is.False);
        }

        [Test]
        public void RejectsMissingArguments()
        {
            Assert.Throws<ArgumentNullException>(() => VolumeSettings.FromJson(null, out _));
            Assert.Throws<ArgumentNullException>(() => VolumeSettings.FromJson("{}", null, out _));
        }
    }
}

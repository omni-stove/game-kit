using GameKit.Core;
using NUnit.Framework;
using Shooter.Core;
using Shooter.Runtime;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shooter.Tests.EditMode
{
    public sealed class SoundCueSubtitlesTuningFileTests
    {
        private GameContent _content;
        private TextAsset _asset;

        [TearDown]
        public void TearDown()
        {
            GameContent.Use(null);
            if (_asset != null)
            {
                UnityEngine.Object.DestroyImmediate(_asset);
            }

            if (_content != null)
            {
                UnityEngine.Object.DestroyImmediate(_content);
            }

            KitTuning.Reload();
        }

        [TestCase(SoundCueKinds.Gunshot, "subtitle.kind.Gunshot")]
        [TestCase(SoundCueKinds.Footstep, "subtitle.kind.Footstep")]
        [TestCase(SoundCueKinds.Explosion, "subtitle.kind.Explosion")]
        [TestCase(SoundCueKinds.Reload, "subtitle.kind.Reload")]
        [TestCase(SoundCueKinds.Clatter, "subtitle.kind.Clatter")]
        public void TheBundledFileGivesEachShooterKindTheKeyTheLocalizationTablesHave(string kind, string textKey)
        {
            Assert.That(BundledSpec().FindKind(kind)?.TextKey, Is.EqualTo(textKey));
        }

        [Test]
        public void TheBundledFileGivesEveryShooterKindItsSubtitleKey()
        {
            var spec = BundledSpec();

            foreach (var kind in SoundCueKinds.Names)
            {
                Assert.That(spec.FindKind(kind), Is.Not.Null, kind);
            }

            Assert.That(spec.Kinds, Has.Count.EqualTo(SoundCueKinds.Names.Count));
            Assert.That(spec.FarDistance, Is.EqualTo(40f));
            Assert.That(spec.FarTextKey, Is.EqualTo("subtitle.far"));
            Assert.That(spec.DirectionTextKey(SoundCueDirection.BackLeft), Is.EqualTo("subtitle.direction.BackLeft"));
        }

        [Test]
        public void KitTuningReadsTheBundledFile()
        {
            KitTuning.Reload();

            Assert.That(KitTuning.SoundCueSubtitlesResourcePath, Is.EqualTo("Tuning/sound-cue-subtitles"));
            Assert.That(KitTuning.SoundCueSubtitles.FindKind(SoundCueKinds.Gunshot), Is.Not.Null);
        }

        [Test]
        public void TheGameContentFileIsReadBeforeResources()
        {
            _content = ScriptableObject.CreateInstance<GameContent>();
            _content.name = "Arena";
            _asset = new TextAsset("{\"kinds\": [{\"id\": \"gunshot\", \"textKey\": \"arena.gunshot\"}], \"farDistance\": 15}")
            {
                name = "sound-cue-subtitles",
            };
            _content.SoundCueSubtitlesTuning = _asset;
            GameContent.Use(_content);
            KitTuning.Reload();

            LogAssert.Expect(LogType.Log, "[Tuning] read GameContent 'Arena' (sound-cue-subtitles)");
            var spec = KitTuning.SoundCueSubtitles;

            Assert.That(spec.FindKind(SoundCueKinds.Gunshot).TextKey, Is.EqualTo("arena.gunshot"));
            Assert.That(spec.FindKind(SoundCueKinds.Footstep), Is.Null, "a kind left out of the game's file is not subtitled");
            Assert.That(spec.FarDistance, Is.EqualTo(15f));
            Assert.That(spec.FarTextKey, Is.EqualTo(SoundCueSubtitleSpec.DefaultFarTextKey), "a left-out item keeps the kit value");
        }

        [Test]
        public void ABrokenFileFallsBackToTheDefaultSpec()
        {
            _content = ScriptableObject.CreateInstance<GameContent>();
            _content.name = "Broken";
            _asset = new TextAsset("{\"farDistance\": -1}") { name = "sound-cue-subtitles" };
            _content.SoundCueSubtitlesTuning = _asset;
            GameContent.Use(_content);
            KitTuning.Reload();

            LogAssert.Expect(LogType.Log, "[Tuning] read GameContent 'Broken' (sound-cue-subtitles)");
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(@"(?s)^\[Tuning\] .*'farDistance'.*; using the default values instead$"));
            var spec = KitTuning.SoundCueSubtitles;

            Assert.That(spec, Is.SameAs(SoundCueSubtitleSpec.Default));
        }

        private static SoundCueSubtitleSpec BundledSpec()
        {
            var asset = Resources.Load<TextAsset>(SoundCueSubtitleJson.ResourcePath);
            Assert.That(asset, Is.Not.Null, "the kit ships Resources/Tuning/sound-cue-subtitles.json");
            return SoundCueSubtitleJson.Parse(asset.text, "Resources/Tuning/sound-cue-subtitles.json");
        }
    }
}

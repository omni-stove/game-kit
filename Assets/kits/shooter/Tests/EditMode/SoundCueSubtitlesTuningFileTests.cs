using System;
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

        [Test]
        public void TheBundledFileGivesEveryShooterKindItsSubtitleKey()
        {
            var asset = Resources.Load<TextAsset>(SoundCueSubtitleJson.ResourcePath);
            Assert.That(asset, Is.Not.Null, "the kit ships Resources/Tuning/sound-cue-subtitles.json");

            var spec = SoundCueSubtitleJson.Parse(asset.text, "Resources/Tuning/sound-cue-subtitles.json");

            foreach (SoundCueKind kind in Enum.GetValues(typeof(SoundCueKind)))
            {
                var entry = spec.FindKind(kind.Id());
                Assert.That(entry, Is.Not.Null, kind.ToString());
                Assert.That(entry.TextKey, Is.EqualTo("subtitle.kind." + kind), "the keys the localization tables already have");
            }

            Assert.That(spec.Kinds, Has.Count.EqualTo(Enum.GetValues(typeof(SoundCueKind)).Length));
            Assert.That(spec.FarDistance, Is.EqualTo(40f));
            Assert.That(spec.FarTextKey, Is.EqualTo("subtitle.far"));
            Assert.That(spec.DirectionTextKey(SoundCueDirection.BackLeft), Is.EqualTo("subtitle.direction.BackLeft"));
        }

        [Test]
        public void KitTuningReadsTheBundledFile()
        {
            KitTuning.Reload();

            Assert.That(KitTuning.SoundCueSubtitlesResourcePath, Is.EqualTo("Tuning/sound-cue-subtitles"));
            Assert.That(KitTuning.SoundCueSubtitles.FindKind(SoundCueKinds.GunshotId), Is.Not.Null);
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

            Assert.That(spec.FindKind(SoundCueKinds.GunshotId).TextKey, Is.EqualTo("arena.gunshot"));
            Assert.That(spec.FindKind(SoundCueKinds.FootstepId), Is.Null, "a kind left out of the game's file is not subtitled");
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
    }
}

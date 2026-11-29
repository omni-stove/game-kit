using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core.Surfaces;
using GameKit.Runtime.Surfaces;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // 材質のカタログそのものの規則は core の FootstepSurfaceCatalogTests が確かめるので、ここは shooter の足音の鳴らし方と PresentationCatalog への落とし先だけを見る。
    public sealed class CharacterAudioFootstepTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
        }

        private AudioClip Clip(string name)
        {
            var clip = AudioClip.Create(name, 441, 1, 44100, false);
            _created.Add(clip);
            return clip;
        }

        private FootstepSurfaceCatalog Catalog(params FootstepSurfaceSounds[] surfaces)
        {
            var catalog = ScriptableObject.CreateInstance<FootstepSurfaceCatalog>();
            _created.Add(catalog);
            catalog.SetSurfaces(surfaces);
            return catalog;
        }

        private PresentationCatalog Legacy(AudioClip footstep, AudioClip landing)
        {
            var catalog = ScriptableObject.CreateInstance<PresentationCatalog>();
            _created.Add(catalog);
            catalog.Footstep = footstep;
            catalog.Landing = landing;
            return catalog;
        }

        private GameObject Create(string name)
        {
            var go = new GameObject(name);
            _created.Add(go);
            return go;
        }

        private CharacterAudio CreateAudio(FootstepSurfaceCatalog surfaces, PresentationCatalog legacy)
        {
            var audio = Create("Body").AddComponent<CharacterAudio>();
            audio.SurfaceCatalog = surfaces;
            audio.Catalog = legacy;
            return audio;
        }

        private GameObject Floor(string materialId, Vector3 topCenter)
        {
            var floor = Create("Floor_" + materialId);
            floor.transform.position = topCenter + (Vector3.down * 0.5f);
            floor.AddComponent<BoxCollider>().size = new Vector3(4f, 1f, 4f);
            if (materialId != null)
            {
                floor.AddComponent<SurfaceMaterial>().Id = materialId;
            }

            return floor;
        }

        private static List<AudioClip> Collect(
            FootstepSurfaceCatalog catalog, PresentationCatalog legacy, string materialId, FootstepCueKind kind, out string source)
        {
            var into = new List<AudioClip>();
            source = CharacterAudio.CollectClips(catalog, legacy, materialId, kind, into);
            return into;
        }

        [Test]
        public void CollectNamesTheCoreSourceWhenTheSurfaceCatalogHasClips()
        {
            var metal = new[] { Clip("m1"), Clip("m2") };
            var defaultStep = Clip("d");
            var catalog = Catalog(
                new FootstepSurfaceSounds(SurfaceMaterialId.DefaultId, new[] { defaultStep }, new[] { Clip("dl") }),
                new FootstepSurfaceSounds("metal", metal, new[] { Clip("ml") }));
            var legacy = Legacy(Clip("legacy"), Clip("legacyLanding"));

            Assert.That(Collect(catalog, legacy, " metal ", FootstepCueKind.Footstep, out var own), Is.EqualTo(metal));
            Assert.That(own, Is.EqualTo(nameof(FootstepClipSource.Surface)));

            Assert.That(Collect(catalog, legacy, "glass", FootstepCueKind.Footstep, out var fallback), Is.EqualTo(new[] { defaultStep }));
            Assert.That(fallback, Is.EqualTo(nameof(FootstepClipSource.Default)), "the default surface wins over the presentation catalog");
        }

        [Test]
        public void CollectFallsBackToThePresentationCatalogWhenDefaultIsEmptyOrTheCatalogIsMissing()
        {
            var legacyStep = Clip("legacy");
            var legacyLanding = Clip("legacyLanding");
            var legacy = Legacy(legacyStep, legacyLanding);
            var emptyDefault = Catalog(new FootstepSurfaceSounds(SurfaceMaterialId.DefaultId, null, null));

            Assert.That(Collect(emptyDefault, legacy, "metal", FootstepCueKind.Footstep, out var fromEmpty), Is.EqualTo(new[] { legacyStep }));
            Assert.That(fromEmpty, Is.EqualTo(CharacterAudio.PresentationCatalogSource));

            Assert.That(Collect(null, legacy, "metal", FootstepCueKind.Landing, out var fromMissing), Is.EqualTo(new[] { legacyLanding }));
            Assert.That(fromMissing, Is.EqualTo(CharacterAudio.PresentationCatalogSource));

            Assert.That(Collect(null, null, "metal", FootstepCueKind.Footstep, out var none), Is.Empty);
            Assert.That(none, Is.EqualTo(nameof(FootstepClipSource.None)));
        }

        [Test]
        public void CollectRejectsBadArguments()
        {
            Assert.Throws<ArgumentNullException>(
                () => CharacterAudio.CollectClips(null, null, "metal", FootstepCueKind.Footstep, null));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CharacterAudio.CollectClips(null, null, "metal", FootstepCueKind.None, new List<AudioClip>()));
        }

        [Test]
        public void CharacterAudioPlaysTheSurfaceClipsAndLogsWhenTheSurfaceChanges()
        {
            var concrete = Clip("concrete");
            var metal = Clip("metal");
            var audio = CreateAudio(
                Catalog(
                    new FootstepSurfaceSounds(SurfaceMaterialId.DefaultId, new[] { Clip("d") }, new[] { Clip("dl") }),
                    new FootstepSurfaceSounds("concrete", new[] { concrete }, null),
                    new FootstepSurfaceSounds("metal", new[] { metal }, null)),
                null);

            LogAssert.Expect(LogType.Log, new Regex(Regex.Escape(CharacterAudio.FootstepLogTag) + @" 'Body' surface \(none\) -> concrete .*'concrete' from Surface"));
            Assert.That(audio.PlayFootstep(FootstepCueKind.Footstep, 0.5f, "concrete"), Is.SameAs(concrete));
            Assert.That(audio.PlayFootstep(FootstepCueKind.Footstep, 0.5f, "concrete"), Is.SameAs(concrete), "the same surface logs nothing");

            LogAssert.Expect(LogType.Log, new Regex(Regex.Escape(CharacterAudio.FootstepLogTag) + " 'Body' surface concrete -> metal"));
            Assert.That(audio.PlayFootstep(FootstepCueKind.Footstep, 0.5f, "metal"), Is.SameAs(metal));
            Assert.That(audio.LastSurfaceId, Is.EqualTo("metal"));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void CharacterAudioDoesNotRepeatAFootstepOnTheSameSurface()
        {
            var clips = new[] { Clip("a"), Clip("b") };
            var audio = CreateAudio(
                Catalog(new FootstepSurfaceSounds(SurfaceMaterialId.DefaultId, clips, new[] { Clip("land") })),
                null);

            var previous = audio.PlayFootstep(FootstepCueKind.Footstep, 1f, SurfaceMaterialId.DefaultId);
            for (var i = 0; i < 10; i++)
            {
                var next = audio.PlayFootstep(FootstepCueKind.Footstep, 1f, SurfaceMaterialId.DefaultId);
                Assert.That(next, Is.Not.SameAs(previous));
                previous = next;
            }
        }

        [Test]
        public void CharacterAudioWithoutTheSurfaceCatalogPlaysThePresentationCatalogSounds()
        {
            var legacyStep = Clip("legacy");
            var legacyLanding = Clip("legacyLanding");
            var audio = CreateAudio(null, Legacy(legacyStep, legacyLanding));

            LogAssert.Expect(
                LogType.Log, new Regex(Regex.Escape(CharacterAudio.FootstepLogTag) + @" 'Body' surface \(none\) -> metal .* from " + CharacterAudio.PresentationCatalogSource + @"\)"));
            Assert.That(audio.PlayFootstep(FootstepCueKind.Footstep, 1f, "metal"), Is.SameAs(legacyStep));
            Assert.That(audio.PlayFootstep(FootstepCueKind.Landing, 1f, "metal"), Is.SameAs(legacyLanding));
            Assert.That(audio.GetComponent<AudioSource>(), Is.Not.Null);
        }

        [Test]
        public void CharacterAudioWithNoSoundsStaysSilent()
        {
            var audio = CreateAudio(null, null);

            Assert.That(audio.PlayFootstep(FootstepCueKind.Footstep, 1f, "metal"), Is.Null);
            Assert.That(audio.PlayFootstep(FootstepCueKind.None, 0f, "metal"), Is.Null);
            Assert.That(audio.GetComponent<AudioSource>(), Is.Null, "no AudioSource until something plays");
            Assert.That(audio.LastSurfaceId, Is.Null);
        }

        [Test]
        public void ANonLocalFootstepRaisesTheFootstepSubtitleCue()
        {
            var audio = CreateAudio(Catalog(new FootstepSurfaceSounds(SurfaceMaterialId.DefaultId, new[] { Clip("d") }, new[] { Clip("dl") })), null);
            audio.transform.position = new Vector3(3f, 0f, 4f);
            var received = new List<GameKit.Runtime.SoundCueSource>();
            Action<GameKit.Runtime.SoundCueSource> onCue = received.Add;
            GameKit.Runtime.SubtitleFeed.CuePlayed += onCue;
            try
            {
                LogAssert.Expect(LogType.Log, new Regex(Regex.Escape(CharacterAudio.FootstepLogTag)));
                audio.PlayFootstep(FootstepCueKind.Footstep, 1f, SurfaceMaterialId.DefaultId);
            }
            finally
            {
                GameKit.Runtime.SubtitleFeed.CuePlayed -= onCue;
            }

            Assert.That(received, Has.Count.EqualTo(1));
            Assert.That(received[0].KindId, Is.EqualTo(Shooter.Core.SoundCueKinds.FootstepId));
            Assert.That(received[0].Position, Is.EqualTo(new Vector3(3f, 0f, 4f)));
            Assert.That(received[0].AudibleDistance, Is.EqualTo(CharacterAudio.DefaultMaxDistance));
        }

        [Test]
        public void ProbeReadsTheFloorUnderTheBodyColliderAndSkipsTheBodyItself()
        {
            Floor("metal", new Vector3(0f, 0f, 0f));
            var audio = CreateAudio(null, null);

            // 原点が足元より上にある本体 (プレイヤーの CharacterController と同じ形)
            audio.transform.position = new Vector3(0f, 1f, 0f);
            var capsule = audio.gameObject.AddComponent<CapsuleCollider>();
            capsule.height = 2f;
            capsule.radius = 0.4f;

            var foot = Create("Foot");
            foot.transform.SetParent(audio.transform, false);
            foot.transform.localPosition = new Vector3(0f, -0.9f, 0f);
            foot.AddComponent<BoxCollider>().size = new Vector3(0.2f, 0.1f, 0.2f);
            Physics.SyncTransforms();

            Assert.That(audio.ProbeSurfaceId(), Is.EqualTo("metal"));
        }

        [Test]
        public void ProbeFollowsTheFloorAndFallsBackToDefault()
        {
            Floor("wood", new Vector3(10f, 0f, 0f));
            Floor(null, new Vector3(20f, 0f, 0f));
            var audio = CreateAudio(null, null);

            audio.transform.position = new Vector3(10f, 0f, 0f);
            Physics.SyncTransforms();
            Assert.That(audio.ProbeSurfaceId(), Is.EqualTo("wood"));

            audio.transform.position = new Vector3(20f, 0f, 0f);
            Physics.SyncTransforms();
            Assert.That(audio.ProbeSurfaceId(), Is.EqualTo(SurfaceMaterialId.DefaultId), "a floor without SurfaceMaterial is default");

            audio.transform.position = new Vector3(10f, 5f, 0f);
            Physics.SyncTransforms();
            Assert.That(audio.ProbeSurfaceId(), Is.EqualTo(SurfaceMaterialId.DefaultId), "nothing under the feet is default");
        }

        [Test]
        public void ProbeSurvivesTheBodyColliderBeingDestroyedAfterStart()
        {
            Floor("metal", new Vector3(30f, 0f, 0f));
            var audio = CreateAudio(null, null);
            audio.transform.position = new Vector3(30f, 0.2f, 0f);
            var capsule = audio.gameObject.AddComponent<CapsuleCollider>();
            capsule.height = 0.4f;
            capsule.radius = 0.1f;
            LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape(CharacterAudio.LogTag)));
            typeof(CharacterAudio).GetMethod("Start", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(audio, null);

            Object.DestroyImmediate(capsule);
            Physics.SyncTransforms();

            Assert.That(audio.ProbeSurfaceId(), Is.EqualTo("metal"));
        }
    }
}

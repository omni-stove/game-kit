using System;
using System.Collections.Generic;
using GameKit.Core.Surfaces;
using GameKit.Runtime.Surfaces;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class FootstepSurfaceCatalogTests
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

        [Test]
        public void ResourcePathFollowsTheCatalogRule()
        {
            Assert.That(FootstepSurfaceCatalog.ResourcePath, Is.EqualTo("Presentation/FootstepSurfaceCatalog"));
        }

        [Test]
        public void LoadPrefersTheGamesContentAndThenResources()
        {
            var content = Catalog();
            var resources = Catalog();
            string asked = null;

            Assert.That(FootstepSurfaceCatalog.Load(() => content, _ => resources), Is.SameAs(content));
            Assert.That(FootstepSurfaceCatalog.Load(() => null, path => { asked = path; return resources; }), Is.SameAs(resources));
            Assert.That(asked, Is.EqualTo("Presentation/FootstepSurfaceCatalog"));
            Assert.That(FootstepSurfaceCatalog.Load(() => null, _ => null), Is.Null);
        }

        [Test]
        public void CollectUsesTheMaterialsOwnClips()
        {
            var metal = new[] { Clip("m1"), Clip("m2") };
            var catalog = Catalog(
                new FootstepSurfaceSounds("default", new[] { Clip("d") }, new[] { Clip("dl") }),
                new FootstepSurfaceSounds("metal", metal, new[] { Clip("ml") }));

            var clips = Collect(catalog, " metal ", FootstepCueKind.Footstep, out var source);

            Assert.That(source, Is.EqualTo(FootstepClipSource.Surface));
            Assert.That(clips, Is.EqualTo(metal));
        }

        [Test]
        public void CollectFallsBackToDefaultForUnknownEmptyOrUnsetMaterials()
        {
            var defaultStep = Clip("d");
            var defaultLanding = Clip("dl");
            var catalog = Catalog(
                new FootstepSurfaceSounds("default", new[] { defaultStep }, new[] { defaultLanding }),
                new FootstepSurfaceSounds("wood", new[] { Clip("w") }, null));

            Assert.That(Collect(catalog, "glass", FootstepCueKind.Footstep, out var unknown), Is.EqualTo(new[] { defaultStep }));
            Assert.That(unknown, Is.EqualTo(FootstepClipSource.Default));

            Assert.That(Collect(catalog, "wood", FootstepCueKind.Landing, out var empty), Is.EqualTo(new[] { defaultLanding }));
            Assert.That(empty, Is.EqualTo(FootstepClipSource.Default));

            Assert.That(Collect(catalog, null, FootstepCueKind.Footstep, out var unset), Is.EqualTo(new[] { defaultStep }));
            Assert.That(unset, Is.EqualTo(FootstepClipSource.Default));

            Assert.That(Collect(catalog, "Wood", FootstepCueKind.Footstep, out var otherCase), Is.EqualTo(new[] { defaultStep }));
            Assert.That(otherCase, Is.EqualTo(FootstepClipSource.Default), "ids are case sensitive");
        }

        [Test]
        public void CollectIsSilentWithoutTheCatalogOrAnyClip()
        {
            var emptyDefault = Catalog(new FootstepSurfaceSounds("default", null, null));

            Assert.That(Collect(emptyDefault, "metal", FootstepCueKind.Footstep, out var fromEmpty), Is.Empty);
            Assert.That(fromEmpty, Is.EqualTo(FootstepClipSource.None));

            Assert.That(Collect(Catalog(), "metal", FootstepCueKind.Landing, out var fromNoEntries), Is.Empty);
            Assert.That(fromNoEntries, Is.EqualTo(FootstepClipSource.None));

            Assert.That(Collect(null, "metal", FootstepCueKind.Footstep, out var fromMissing), Is.Empty);
            Assert.That(fromMissing, Is.EqualTo(FootstepClipSource.None));
        }

        [Test]
        public void CollectClearsWhatWasInTheListBefore()
        {
            var into = new List<AudioClip> { Clip("stale") };

            var source = FootstepSurfaceCatalog.CollectClips(null, "metal", FootstepCueKind.Footstep, into);

            Assert.That(source, Is.EqualTo(FootstepClipSource.None));
            Assert.That(into, Is.Empty);
        }

        [Test]
        public void CollectSkipsDestroyedClips()
        {
            var destroyed = Clip("gone");
            var alive = Clip("alive");
            var catalog = Catalog(new FootstepSurfaceSounds("default", new[] { destroyed, alive }, null));
            Object.DestroyImmediate(destroyed);

            Assert.That(Collect(catalog, "default", FootstepCueKind.Footstep, out _), Is.EqualTo(new[] { alive }));
        }

        [Test]
        public void CollectRejectsBadArguments()
        {
            Assert.Throws<ArgumentNullException>(() => FootstepSurfaceCatalog.CollectClips(null, "metal", FootstepCueKind.Footstep, null));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => FootstepSurfaceCatalog.CollectClips(null, "metal", FootstepCueKind.None, new List<AudioClip>()));
        }

        [Test]
        public void PickNeverRepeatsThePreviousClipWhenThereIsAChoice()
        {
            var clips = new[] { Clip("a"), Clip("b"), Clip("c") };

            for (var roll = 0; roll < 2; roll++)
            {
                var fixedRoll = roll;
                var picked = FootstepSurfaceCatalog.PickAvoidingRepeat(clips, clips[1], n =>
                {
                    Assert.That(n, Is.EqualTo(2), "the previous clip is left out of the roll");
                    return fixedRoll;
                });

                Assert.That(picked, Is.Not.SameAs(clips[1]));
            }

            Assert.That(FootstepSurfaceCatalog.PickAvoidingRepeat(clips, clips[0], _ => 0), Is.SameAs(clips[1]));
            Assert.That(FootstepSurfaceCatalog.PickAvoidingRepeat(clips, clips[0], _ => 1), Is.SameAs(clips[2]));
        }

        [Test]
        public void PickUsesEveryClipWhenThePreviousOneIsNotACandidate()
        {
            var clips = new[] { Clip("a"), Clip("b") };
            var other = Clip("other");

            Assert.That(FootstepSurfaceCatalog.PickAvoidingRepeat(clips, other, n => n - 1), Is.SameAs(clips[1]));
            Assert.That(FootstepSurfaceCatalog.PickAvoidingRepeat(clips, null, _ => 0), Is.SameAs(clips[0]));
        }

        [Test]
        public void PickWithOneOrNoClipNeedsNoRoll()
        {
            var only = Clip("only");
            Func<int, int> mustNotRoll = _ => throw new AssertionException("no roll is needed");

            Assert.That(FootstepSurfaceCatalog.PickAvoidingRepeat(new[] { only }, only, mustNotRoll), Is.SameAs(only),
                "a single clip repeats rather than going silent");
            Assert.That(FootstepSurfaceCatalog.PickAvoidingRepeat(Array.Empty<AudioClip>(), null, mustNotRoll), Is.Null);
        }

        [Test]
        public void PickRejectsBadArgumentsAndOutOfRangeRolls()
        {
            var clips = new[] { Clip("a"), Clip("b") };

            Assert.Throws<ArgumentNullException>(() => FootstepSurfaceCatalog.PickAvoidingRepeat(null, null, _ => 0));
            Assert.Throws<ArgumentNullException>(() => FootstepSurfaceCatalog.PickAvoidingRepeat(clips, null, null));
            Assert.Throws<InvalidOperationException>(() => FootstepSurfaceCatalog.PickAvoidingRepeat(clips, null, n => n));
            Assert.Throws<InvalidOperationException>(() => FootstepSurfaceCatalog.PickAvoidingRepeat(clips, null, _ => -1));
        }

        [Test]
        public void ValidateAcceptsACompleteCatalog()
        {
            var catalog = Catalog(
                new FootstepSurfaceSounds("default", new[] { Clip("d") }, new[] { Clip("dl") }),
                new FootstepSurfaceSounds("metal", new[] { Clip("m") }, null));

            Assert.DoesNotThrow(() => catalog.Validate());
        }

        [Test]
        public void ValidateListsEveryProblem()
        {
            var missing = Clip("missing");
            var catalog = Catalog(
                new FootstepSurfaceSounds("metal", new[] { Clip("m") }, null),
                new FootstepSurfaceSounds("metal", new[] { missing }, null),
                new FootstepSurfaceSounds("wood", null, null),
                null);
            catalog.name = "Broken";
            Object.DestroyImmediate(missing);

            var thrown = Assert.Throws<CatalogValidationException>(() => catalog.Validate());

            Assert.That(thrown.Message, Does.StartWith("footstep surface catalog 'Broken': "));
            Assert.That(thrown.Message, Does.Contain("surface #1 ('metal') uses a material id already used by another entry"));
            Assert.That(thrown.Message, Does.Contain("surface #1 ('metal') footstep #0 is missing"));
            Assert.That(thrown.Message, Does.Contain("surface #2 ('wood') has no footstep or landing clip"));
            Assert.That(thrown.Message, Does.Contain("surface #3 is empty"));
            Assert.That(thrown.Message, Does.Contain("has no 'default' surface"));
        }

        [Test]
        public void ValidateRequiresBothDefaultSounds()
        {
            var catalog = Catalog(new FootstepSurfaceSounds("default", new[] { Clip("d") }, null));

            var thrown = Assert.Throws<CatalogValidationException>(() => catalog.Validate());

            Assert.That(thrown.Message, Does.Contain("'default' surface has no landing clip"));
            Assert.That(thrown.Message, Does.Not.Contain("has no footstep clip"));
        }

        [Test]
        public void SurfaceSoundsNormalizeTheirMaterialId()
        {
            Assert.That(new FootstepSurfaceSounds("  wood ", null, null).MaterialId, Is.EqualTo("wood"));
            Assert.That(new FootstepSurfaceSounds(" ", null, null).MaterialId, Is.EqualTo("default"));
            Assert.That(new FootstepSurfaceSounds().MaterialId, Is.EqualTo("default"));
            Assert.That(new FootstepSurfaceSounds().Footsteps, Is.Empty);
        }

        [Test]
        public void SetSurfacesCopiesTheListAndNullClearsIt()
        {
            var entries = new List<FootstepSurfaceSounds> { new FootstepSurfaceSounds("metal", null, null) };
            var catalog = Catalog();
            catalog.SetSurfaces(entries);
            entries.Clear();

            Assert.That(catalog.Surfaces.Count, Is.EqualTo(1));

            catalog.SetSurfaces(null);
            Assert.That(catalog.Surfaces, Is.Empty);
        }

        private static List<AudioClip> Collect(FootstepSurfaceCatalog catalog, string materialId, FootstepCueKind kind, out FootstepClipSource source)
        {
            var into = new List<AudioClip>();
            source = FootstepSurfaceCatalog.CollectClips(catalog, materialId, kind, into);
            return into;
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
    }
}

using System.Collections.Generic;
using GameKit.Runtime.Surfaces;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class SurfaceImpactCatalogTests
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
            Assert.That(SurfaceImpactCatalog.ResourcePath, Is.EqualTo("Presentation/SurfaceImpactCatalog"));
            Assert.That(SurfaceImpactCatalog.ResourcePath, Is.EqualTo(CatalogResourcePath.For(SurfaceImpactCatalog.CatalogName)));
        }

        [Test]
        public void LoadPrefersTheGamesContentAndThenResources()
        {
            var content = Catalog();
            var resources = Catalog();
            string asked = null;

            Assert.That(SurfaceImpactCatalog.Load(() => content, _ => resources), Is.SameAs(content));
            Assert.That(SurfaceImpactCatalog.Load(() => null, path => { asked = path; return resources; }), Is.SameAs(resources));
            Assert.That(asked, Is.EqualTo("Presentation/SurfaceImpactCatalog"));
            Assert.That(SurfaceImpactCatalog.Load(() => null, _ => null), Is.Null);
        }

        [Test]
        public void ResolveFindsTheMaterialThenFallsBackToDefault()
        {
            var metal = Entry("metal");
            var fallback = Entry("default");
            var catalog = Catalog(metal, fallback);

            Assert.That(catalog.Resolve("metal"), Is.SameAs(metal));
            Assert.That(catalog.Resolve("  metal "), Is.SameAs(metal), "ids are trimmed like SurfaceMaterial ids");
            Assert.That(catalog.Resolve("glass"), Is.SameAs(fallback));
            Assert.That(catalog.Resolve(null), Is.SameAs(fallback));
            Assert.That(catalog.Resolve("Metal"), Is.SameAs(fallback), "ids are case sensitive");
        }

        [Test]
        public void ResolveReturnsNullWithoutTheMaterialADefaultOrTheCatalog()
        {
            var catalog = Catalog(Entry("metal"));

            Assert.That(catalog.Resolve("wood"), Is.Null);
            Assert.That(catalog.TryGetSurface("wood", out var assets), Is.False);
            Assert.That(assets, Is.Null);
            Assert.That(Catalog().Resolve("metal"), Is.Null);
            Assert.That(SurfaceImpactCatalog.Resolve(null, "metal"), Is.Null);
            Assert.That(SurfaceImpactCatalog.Resolve(catalog, "metal"), Is.SameAs(catalog.Surfaces[0]));
        }

        [Test]
        public void ResolveDoesNotFillEmptySlotsFromDefault()
        {
            var soundOnly = new SurfaceImpactAssets("metal", null, 0.1f, null, Track(AudioClip.Create("ping", 441, 1, 44100, false)));
            var catalog = Catalog(soundOnly, Entry("default"));

            var resolved = catalog.Resolve("metal");

            Assert.That(resolved, Is.SameAs(soundOnly));
            Assert.That(resolved.Decal, Is.Null);
            Assert.That(resolved.Effect, Is.Null);
            Assert.That(resolved.Sound, Is.Not.Null);
        }

        [Test]
        public void DestroyedAssetsReadAsEmpty()
        {
            var entry = Entry("metal");
            Object.DestroyImmediate(entry.Decal);
            Object.DestroyImmediate(entry.Effect);
            Object.DestroyImmediate(entry.Sound);

            Assert.That(ReferenceEquals(entry.Decal, null), Is.True);
            Assert.That(ReferenceEquals(entry.Effect, null), Is.True);
            Assert.That(ReferenceEquals(entry.Sound, null), Is.True);
        }

        [Test]
        public void AnEffectAssetIsPlayableOnlyWhenItHasSomethingToPlay()
        {
            var prefab = Track(new GameObject("MetalHit"));
            var asset = Track(ScriptableObject.CreateInstance<RecordingEffectAsset>());
            var entry = new SurfaceImpactAssets("metal", null, 0.1f, asset, prefab, null);

            Assert.That(entry.EffectAsset, Is.SameAs(asset));
            Assert.That(entry.Effect, Is.SameAs(prefab), "the prefab slot is kept next to the asset");
            Assert.That(entry.PlayableEffectAsset, Is.SameAs(asset));
            Assert.That(entry.EffectReference, Is.EqualTo(new EffectReference(asset, prefab)));

            asset.Playable = false;
            Assert.That(entry.PlayableEffectAsset, Is.Null, "an asset with nothing to play leaves the prefab in charge");
            Assert.That(entry.EffectAsset, Is.SameAs(asset));

            var prefabOnly = new SurfaceImpactAssets("metal", null, 0.1f, prefab, null);
            Assert.That(prefabOnly.EffectAsset, Is.Null);
            Assert.That(prefabOnly.PlayableEffectAsset, Is.Null);
            Assert.That(prefabOnly.EffectReference, Is.EqualTo(new EffectReference(prefab)));

            var bare = new SurfaceImpactAssets("metal", null, 0.1f, null, null);
            Assert.That(bare.PlayableEffectAsset, Is.Null);
            Assert.That(bare.EffectReference.IsSet, Is.False);
        }

        [Test]
        public void ADestroyedEffectAssetReadsAsEmpty()
        {
            var asset = Track(ScriptableObject.CreateInstance<RecordingEffectAsset>());
            var entry = new SurfaceImpactAssets("metal", null, 0.1f, asset, null, null);
            Object.DestroyImmediate(asset);

            Assert.That(ReferenceEquals(entry.EffectAsset, null), Is.True);
            Assert.That(ReferenceEquals(entry.PlayableEffectAsset, null), Is.True);
        }

        [Test]
        public void AnEntryWithOnlyAnEffectAssetPassesValidation()
        {
            var asset = Track(ScriptableObject.CreateInstance<RecordingEffectAsset>());
            var effectOnly = new SurfaceImpactAssets("metal", null, 0.1f, asset, null, null);

            Assert.DoesNotThrow(() => Catalog(Entry("default"), effectOnly).Validate());
        }

        [Test]
        public void AnEntryWhoseOnlyEffectAssetHasNothingToPlayFailsValidation()
        {
            var asset = Track(ScriptableObject.CreateInstance<RecordingEffectAsset>());
            asset.Playable = false;
            var catalog = Catalog(Entry("default"), new SurfaceImpactAssets("metal", null, 0.1f, asset, null, null));

            var thrown = Assert.Throws<CatalogValidationException>(() => catalog.Validate());

            Assert.That(thrown.Message, Does.Contain("surface #1 ('metal') has no decal, effect or sound"));
        }

        [Test]
        public void EntriesNormalizeTheirMaterialId()
        {
            Assert.That(new SurfaceImpactAssets(" wood ", null, 0.1f, null, null).MaterialId, Is.EqualTo("wood"));
            Assert.That(new SurfaceImpactAssets(null, null, 0.1f, null, null).MaterialId, Is.EqualTo("default"));
            Assert.That(new SurfaceImpactAssets().MaterialId, Is.EqualTo("default"));
            Assert.That(new SurfaceImpactAssets().DecalSize, Is.EqualTo(0.12f));
        }

        [Test]
        public void ACompleteCatalogPassesValidation()
        {
            Assert.DoesNotThrow(() => Catalog(Entry("default"), Entry("metal")).Validate());
        }

        [Test]
        public void AnEntryWithOnlySomeAssetsPassesValidation()
        {
            var soundOnly = new SurfaceImpactAssets("glass", null, 0.1f, null, Track(AudioClip.Create("glass", 441, 1, 44100, false)));

            Assert.DoesNotThrow(() => Catalog(Entry("default"), soundOnly).Validate());
        }

        [Test]
        public void ValidationListsEveryProblem()
        {
            var catalog = Catalog(
                Entry("metal"),
                Entry("metal"),
                new SurfaceImpactAssets("wood", null, 0f, null, null),
                null);
            catalog.name = "Broken";

            var thrown = Assert.Throws<CatalogValidationException>(() => catalog.Validate());

            Assert.That(thrown.Message, Does.StartWith("surface impact catalog 'Broken': "));
            Assert.That(thrown.Message, Does.Contain("surface #1 ('metal') uses a material id already used by another entry"));
            Assert.That(thrown.Message, Does.Contain("surface #2 ('wood') has no decal, effect or sound"));
            Assert.That(thrown.Message, Does.Contain("surface #2 ('wood') decal size 0 is not a finite number > 0"));
            Assert.That(thrown.Message, Does.Contain("surface #3 is empty"));
            Assert.That(thrown.Message, Does.Contain("has no 'default' surface"));
        }

        [Test]
        public void AnEmptyCatalogFailsValidation()
        {
            var thrown = Assert.Throws<CatalogValidationException>(() => Catalog().Validate());

            Assert.That(thrown.Message, Does.Contain("has no surfaces"));
            Assert.That(thrown.Message, Does.Not.Contain("'default'"), "the missing default is not reported twice");
        }

        [Test]
        public void SetSurfacesCopiesTheListAndNullClearsIt()
        {
            var entries = new List<SurfaceImpactAssets> { Entry("metal") };
            var catalog = Catalog();
            catalog.SetSurfaces(entries);
            entries.Clear();

            Assert.That(catalog.Surfaces.Count, Is.EqualTo(1));

            catalog.SetSurfaces(null);
            Assert.That(catalog.Surfaces, Is.Empty);
        }

        private SurfaceImpactCatalog Catalog(params SurfaceImpactAssets[] entries)
        {
            var catalog = Track(ScriptableObject.CreateInstance<SurfaceImpactCatalog>());
            catalog.name = "TestSurfaceImpactCatalog";
            catalog.SetSurfaces(entries);
            return catalog;
        }

        private SurfaceImpactAssets Entry(string materialId)
        {
            var decal = Track(new Material(Shader.Find("Hidden/InternalErrorShader")));
            var effect = Track(new GameObject(materialId + "Hit"));
            var sound = Track(AudioClip.Create(materialId + "Hit", 441, 1, 44100, false));
            return new SurfaceImpactAssets(materialId, decal, 0.1f, effect, sound);
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}

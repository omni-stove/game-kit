using System;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class CatalogLoaderTests
    {
        private const string Path = "Presentation/TestCatalog";

        private ScriptableObject _fromContent;
        private ScriptableObject _fromResources;

        [SetUp]
        public void SetUp()
        {
            _fromContent = ScriptableObject.CreateInstance<ScriptableObject>();
            _fromResources = ScriptableObject.CreateInstance<ScriptableObject>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_fromContent != null)
            {
                Object.DestroyImmediate(_fromContent);
            }

            if (_fromResources != null)
            {
                Object.DestroyImmediate(_fromResources);
            }
        }

        [Test]
        public void TheGameContentWinsOverResources()
        {
            var read = 0;

            var loaded = CatalogLoader.Load(() => _fromContent, Path, _ =>
            {
                read++;
                return _fromResources;
            });

            Assert.That(loaded, Is.SameAs(_fromContent));
            Assert.That(read, Is.EqualTo(0), "Resources is not read when the content has the catalog");
        }

        [Test]
        public void AnEmptyContentSlotReadsTheResourcePath()
        {
            string asked = null;

            var loaded = CatalogLoader.Load<ScriptableObject>(() => null, Path, path =>
            {
                asked = path;
                return _fromResources;
            });

            Assert.That(loaded, Is.SameAs(_fromResources));
            Assert.That(asked, Is.EqualTo(Path));
        }

        [Test]
        public void ADestroyedContentAssetFallsBackToResources()
        {
            var destroyed = ScriptableObject.CreateInstance<ScriptableObject>();
            Object.DestroyImmediate(destroyed);

            var loaded = CatalogLoader.Load(() => destroyed, Path, _ => _fromResources);

            Assert.That(loaded, Is.SameAs(_fromResources));
        }

        [Test]
        public void NothingAnywhereGivesARealNull()
        {
            var destroyed = ScriptableObject.CreateInstance<ScriptableObject>();
            Object.DestroyImmediate(destroyed);

            var loaded = CatalogLoader.Load<ScriptableObject>(() => null, Path, _ => destroyed);

            Assert.That(ReferenceEquals(loaded, null), Is.True, "callers can use ?? on the result");
        }

        [Test]
        public void AMissingResourceLoadsAsNull()
        {
            var loaded = CatalogLoader.Load<ScriptableObject>(() => null, "GameKitRuntimeTests/NoSuchCatalog");

            Assert.That(loaded, Is.Null);
        }

        [Test]
        public void BadArgumentsAreRejected()
        {
            Assert.Throws<ArgumentNullException>(() => CatalogLoader.Load<ScriptableObject>(null, Path));
            Assert.Throws<ArgumentException>(() => CatalogLoader.Load<ScriptableObject>(() => null, null));
            Assert.Throws<ArgumentException>(() => CatalogLoader.Load<ScriptableObject>(() => null, string.Empty));
            Assert.Throws<ArgumentNullException>(() => CatalogLoader.Load<ScriptableObject>(() => null, Path, null));
        }

        [Test]
        public void TheResourcePathFollowsTheFolderAndSuffixRule()
        {
            Assert.That(CatalogResourcePath.DefaultFolder, Is.EqualTo("Presentation"));
            Assert.That(CatalogResourcePath.Suffix, Is.EqualTo("Catalog"));
            Assert.That(CatalogResourcePath.For("Impact"), Is.EqualTo("Presentation/ImpactCatalog"));
            Assert.That(CatalogResourcePath.For("Visuals", "Impact"), Is.EqualTo("Visuals/ImpactCatalog"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("Bad Name")]
        [TestCase("Sub/Impact")]
        [TestCase("Sub\\Impact")]
        [TestCase("Impact.asset")]
        [TestCase("ImpactCatalog")]
        public void ABadCatalogNameIsRejected(string name)
        {
            Assert.Throws<ArgumentException>(() => CatalogResourcePath.For(name));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("Presentation/Sub")]
        [TestCase("Bad Folder")]
        public void ABadFolderIsRejected(string folder)
        {
            Assert.Throws<ArgumentException>(() => CatalogResourcePath.For(folder, "Impact"));
        }
    }
}

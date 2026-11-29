using System;
using System.Reflection;
using GameKit.Runtime.Surfaces;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    // GameKitRuntimeBoundaryTests は GameKit.Runtime の名前空間を求めるので、下の名前空間に置いた材質の型はここで確かめる。
    public sealed class GameKitRuntimeSurfacesBoundaryTests
    {
        private static readonly Type[] _surfaceTypes =
        {
            typeof(SurfaceMaterial),
            typeof(FootstepSurfaceCatalog),
            typeof(FootstepSurfaceSounds),
            typeof(FootstepClipSource),
            typeof(SurfaceImpactCatalog),
            typeof(SurfaceImpactAssets),
        };

        [TestCaseSource(nameof(_surfaceTypes))]
        public void SurfaceTypeIsPublicInTheGameKitRuntime(Type type)
        {
            Assert.That(type.Namespace, Is.EqualTo("GameKit.Runtime.Surfaces"));
            Assert.That(type.Assembly, Is.SameAs(typeof(CatalogLoader).Assembly));
            Assert.That(type.IsPublic, Is.True);
        }

        [TestCase(typeof(FootstepSurfaceCatalog), "FootstepSurfaceCatalog")]
        [TestCase(typeof(SurfaceImpactCatalog), "SurfaceImpactCatalog")]
        public void TheCatalogIsMadeFromTheGameKitMenu(Type type, string fileName)
        {
            var menu = type.GetCustomAttribute<CreateAssetMenuAttribute>();

            Assert.That(menu, Is.Not.Null);
            Assert.That(menu.menuName, Does.StartWith("GameKit/"));
            Assert.That(menu.fileName, Is.EqualTo(fileName));
        }

        [Test]
        public void TheSurfaceMaterialIsOnePerObject()
        {
            Assert.That(typeof(SurfaceMaterial).GetCustomAttribute<DisallowMultipleComponent>(), Is.Not.Null);
            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(SurfaceMaterial)), Is.True);
        }
    }
}

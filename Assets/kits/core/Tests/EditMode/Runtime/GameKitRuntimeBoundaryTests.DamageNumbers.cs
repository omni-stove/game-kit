using System;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] DamageNumbersTypes =
        {
            typeof(DamageNumberCatalog),
        };

        [Test]
        public void TheDamageNumberCatalogKeepsItsPlaceFromTheShooterKit()
        {
            Assert.That(DamageNumberCatalog.CatalogName, Is.EqualTo("DamageNumber"));
            Assert.That(DamageNumberCatalog.ResourcePath, Is.EqualTo("Presentation/DamageNumberCatalog"));
        }
    }
}

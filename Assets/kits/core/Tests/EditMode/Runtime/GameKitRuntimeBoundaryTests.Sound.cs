using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] SoundTypes =
        {
            typeof(SoundPlayer),
            typeof(SoundCatalog),
        };

        [Test]
        public void TheSoundCatalogIsMadeFromTheGameKitMenu()
        {
            var menu = typeof(SoundCatalog).GetCustomAttribute<CreateAssetMenuAttribute>();

            Assert.That(menu, Is.Not.Null);
            Assert.That(menu.menuName, Does.StartWith("GameKit/"));
            Assert.That(menu.fileName, Is.EqualTo("SoundCatalog"));
            Assert.That(SoundCatalog.ResourcePath, Is.EqualTo("Presentation/SoundCatalog"));
        }

        [Test]
        public void TheSoundPlayerIsAComponentAGameCanPlaceItself()
        {
            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(SoundPlayer)), Is.True);
            Assert.That(typeof(SoundPlayer).IsSealed, Is.True);
            Assert.That(SoundPlayer.LogTag, Is.EqualTo("[Sound]"));
        }
    }
}

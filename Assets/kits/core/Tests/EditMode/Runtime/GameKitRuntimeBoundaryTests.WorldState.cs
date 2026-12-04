using System;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] WorldStateTypes =
        {
            typeof(IWorldStateSource),
            typeof(PersistentObject),
            typeof(WorldStateRestorer),
            typeof(WorldStateStore),
        };

        [Test]
        public void ThePersistentObjectAndTheRestorerAreComponentsThatLogUnderTheSaveTag()
        {
            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(PersistentObject)), Is.True);
            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(WorldStateRestorer)), Is.True);
            Assert.That(typeof(IWorldStateSource).IsAssignableFrom(typeof(WorldStateStore)), Is.True);
            Assert.That(PersistentObject.LogTag, Is.EqualTo("[Save]"));
            Assert.That(WorldStateRestorer.LogTag, Is.EqualTo("[Save]"));
            Assert.That(WorldStateStore.LogTag, Is.EqualTo("[Save]"));
        }
    }
}

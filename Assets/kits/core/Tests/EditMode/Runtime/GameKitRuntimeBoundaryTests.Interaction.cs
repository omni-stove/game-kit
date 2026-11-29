using System;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] InteractionTypes =
        {
            typeof(GroupHold),
            typeof(GroupHoldDefinition),
            typeof(GroupHoldInteractable),
            typeof(GroupHoldLog),
            typeof(GroupHoldSpec),
            typeof(GroupHoldStep),
            typeof(IGroupHoldPresserResolver),
            typeof(LayerGroupHoldPresserResolver),
        };

        [Test]
        public void TheGroupHoldReadsAnAssetAndAReplaceablePresserResolver()
        {
            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(GroupHoldInteractable)), Is.True);
            Assert.That(typeof(ScriptableObject).IsAssignableFrom(typeof(GroupHoldDefinition)), Is.True);
            Assert.That(typeof(IGroupHoldPresserResolver).IsInterface, Is.True);
            Assert.That(typeof(GroupHoldInteractable).GetProperty(nameof(GroupHoldInteractable.PresserResolver)).PropertyType, Is.EqualTo(typeof(IGroupHoldPresserResolver)));
            Assert.That(typeof(IGroupHoldPresserResolver).IsAssignableFrom(typeof(LayerGroupHoldPresserResolver)), Is.True);
            Assert.That(GroupHoldLog.Tag, Is.EqualTo("[GroupHold]"));
        }
    }
}

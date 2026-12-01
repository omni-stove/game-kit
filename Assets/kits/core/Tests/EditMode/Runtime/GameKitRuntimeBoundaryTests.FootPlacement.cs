using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] FootPlacementTypes =
        {
            typeof(FootPlacementRig),
            typeof(FootPlacementSettings),
        };

        [Test]
        public void TheFootPlacementRigReadsAnAssetAndLeavesTheTimingToItsUser()
        {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(FootPlacementRig)), Is.True);
            Assert.That(typeof(ScriptableObject).IsAssignableFrom(typeof(FootPlacementSettings)), Is.True);
            Assert.That(typeof(FootPlacementRig).GetProperty(nameof(FootPlacementRig.Settings)).PropertyType, Is.EqualTo(typeof(FootPlacementSettings)));
            Assert.That(typeof(FootPlacementRig).GetMethod("Update", any), Is.Null);
            Assert.That(typeof(FootPlacementRig).GetMethod("LateUpdate", any), Is.Null);
            Assert.That(typeof(FootPlacementRig).GetMethod("OnAnimatorIK", any), Is.Null);
            Assert.That(FootPlacementRig.LogTag, Is.EqualTo("[FootPlacement]"));

            var menu = typeof(FootPlacementSettings).GetCustomAttribute<CreateAssetMenuAttribute>();
            Assert.That(menu, Is.Not.Null);
            Assert.That(menu.menuName, Does.StartWith("GameKit/"));
            Assert.That(menu.fileName, Is.EqualTo("FootPlacementSettings"));
        }
    }
}

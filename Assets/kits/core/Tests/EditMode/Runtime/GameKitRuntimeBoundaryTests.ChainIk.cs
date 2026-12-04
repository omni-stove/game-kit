using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] ChainIkTypes =
        {
            typeof(ChainIkRig),
            typeof(ChainIkSettings),
        };

        [Test]
        public void TheChainIkRigReadsAnAssetAndLeavesTheTimingToItsUser()
        {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(ChainIkRig)), Is.True);
            Assert.That(typeof(ScriptableObject).IsAssignableFrom(typeof(ChainIkSettings)), Is.True);
            Assert.That(typeof(ChainIkRig).GetProperty(nameof(ChainIkRig.Settings)).PropertyType, Is.EqualTo(typeof(ChainIkSettings)));
            Assert.That(typeof(ChainIkRig).GetMethod("Update", any), Is.Null);
            Assert.That(typeof(ChainIkRig).GetMethod("LateUpdate", any), Is.Null);
            Assert.That(typeof(ChainIkRig).GetMethod("FixedUpdate", any), Is.Null);
            Assert.That(typeof(ChainIkRig).GetMethod("OnAnimatorIK", any), Is.Null);
            Assert.That(typeof(ChainIkRig).GetMethod(nameof(ChainIkRig.Restore), Type.EmptyTypes), Is.Not.Null);
            Assert.That(ChainIkRig.LogTag, Is.EqualTo("[ChainIk]"));

            var menu = typeof(ChainIkSettings).GetCustomAttribute<CreateAssetMenuAttribute>();
            Assert.That(menu, Is.Not.Null);
            Assert.That(menu.menuName, Is.EqualTo("GameKit/Chain Ik Settings"));
            Assert.That(menu.fileName, Is.EqualTo("ChainIkSettings"));
        }
    }
}

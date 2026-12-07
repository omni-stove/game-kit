using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] CameraRigTypes =
        {
            typeof(CameraRig),
            typeof(PairFraming),
        };

        [Test]
        public void TheCameraRigMovesTheCameraAfterTheTargetHasMoved()
        {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(CameraRig)), Is.True);
            Assert.That(typeof(CameraRig).GetMethod("LateUpdate", any), Is.Not.Null);
            Assert.That(typeof(CameraRig).GetMethod("Update", any), Is.Null);
            Assert.That(typeof(CameraRigLog).IsPublic, Is.False);
            Assert.That(CameraRig.LogTag, Is.EqualTo("[CameraRig]"));
        }
    }
}

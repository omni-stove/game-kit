using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] FaceCameraTypes =
        {
            typeof(FaceCamera),
        };

        [Test]
        public void FaceCameraTurnsAfterTheCameraHasMoved()
        {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(FaceCamera)), Is.True);
            Assert.That(typeof(FaceCamera).GetMethod("LateUpdate", any), Is.Not.Null);
            Assert.That(typeof(FaceCamera).GetMethod("Update", any), Is.Null);
        }
    }
}

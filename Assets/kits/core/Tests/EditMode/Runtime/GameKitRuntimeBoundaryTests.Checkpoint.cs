using System;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] CheckpointTypes =
        {
            typeof(CheckpointTrigger),
            typeof(ICheckpointSaver),
        };

        [Test]
        public void TheCheckpointTriggerIsAComponentThatSavesThroughTheSaver()
        {
            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(CheckpointTrigger)), Is.True);
            Assert.That(typeof(ICheckpointSaver).IsInterface, Is.True);
            Assert.That(typeof(CheckpointTrigger).GetProperty(nameof(CheckpointTrigger.Saver)).PropertyType, Is.EqualTo(typeof(ICheckpointSaver)));
        }
    }
}

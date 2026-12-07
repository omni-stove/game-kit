using System;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] AudioTypes =
        {
            typeof(VolumeSettingsStore),
            typeof(VolumeSettingsLog),
            typeof(VolumeApplier),
            typeof(IVolumeSettingsSink),
            typeof(AppliedVolumeSettings),
        };

        [Test]
        public void VolumeSettingsAreSavedUnderTheKitsOwnKey()
        {
            Assert.That(VolumeSettingsStore.DefaultKey, Is.EqualTo("GameKit.VolumeSettings"));
            Assert.That(VolumeSettingsStore.DefaultKey, Does.Not.StartWith("Shooter."));
            Assert.That(VolumeSettingsLog.Tag, Is.EqualTo("[Audio]"));
        }

        [Test]
        public void TheVolumeApplierIsAComponentAGameCanPlaceItself()
        {
            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(VolumeApplier)), Is.True);
            Assert.That(typeof(VolumeApplier).IsSealed, Is.True);
        }
    }
}

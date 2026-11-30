using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea AudioArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(VolumeSettings),
                typeof(VolumeChannel),
            },
            new[]
            {
                typeof(VolumeSettings),
                typeof(VolumeChannel),
            });

        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _commonVolumeChannels = { "Master", "Effects", "Music", "Voice" };

        [Test]
        public void VolumeChannelsHoldOnlyWhatEveryGenreUses()
        {
            // Unity の .NET には Enum.GetNames<TEnum>() が無いので、dotnet でだけ出る CA2263 を止める
#pragma warning disable CA2263
            Assert.That(Enum.GetNames(typeof(VolumeChannel)), Is.EquivalentTo(_commonVolumeChannels));
#pragma warning restore CA2263
            Assert.That(VolumeSettings.Channels, Has.Count.EqualTo(_commonVolumeChannels.Length));
        }

        [Test]
        public void VolumeSettingsHoldNoShooterValues()
        {
            var type = typeof(VolumeSettings);

            Assert.That(type.GetProperty("WeaponVolume"), Is.Null);
            Assert.That(type.GetProperty("HitMarkerVolume"), Is.Null);
            Assert.That(type.GetProperty("SquadVoiceVolume"), Is.Null);
        }
    }
}

using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea SettingsArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(ScreenResolution),
                typeof(GraphicsSettings),
                typeof(GraphicsSpec),
                typeof(GraphicsJson),
                typeof(GraphicsPlan),
                typeof(ControlSettings),
                typeof(ControlSettingsJson),
                typeof(IGameControlSettings),
                typeof(IGameControlSettingsFormat),
                typeof(ControlValue),
                typeof(AccessibilitySettings),
                typeof(AccessibilityValue),
                typeof(ColorVisionMode),
            },
            new[]
            {
                typeof(ScreenResolution),
                typeof(GraphicsSettings),
                typeof(GraphicsSpec),
                typeof(GraphicsJson),
                typeof(GraphicsPlan),
                typeof(ControlSettings),
                typeof(ControlSettingsJson),
                typeof(IGameControlSettings),
                typeof(IGameControlSettingsFormat),
                typeof(AccessibilitySettings),
                typeof(ColorVisionMode),
            });

        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _commonControlValues =
        {
            "MouseSensitivity", "GamepadSensitivity", "FieldOfView", "MasterVolume", "EffectsVolume",
            "CameraShakeIntensity", "StickDeadzone", "RumbleStrength", "UiScale", "MusicVolume",
        };

        [Test]
        public void ControlValuesHoldOnlyWhatEveryGenreUses()
        {
            // Unity の .NET には Enum.GetNames<TEnum>() が無いので、dotnet でだけ出る CA2263 を止める
#pragma warning disable CA2263
            Assert.That(Enum.GetNames(typeof(ControlValue)), Is.EquivalentTo(_commonControlValues));
#pragma warning restore CA2263
        }

        [Test]
        public void ControlSettingsHoldNoShooterValues()
        {
            var type = typeof(ControlSettings);

            Assert.That(type.GetProperty("AdsSensitivity"), Is.Null);
            Assert.That(type.GetProperty("ViewmodelMotionIntensity"), Is.Null);
            Assert.That(type.GetProperty("ShowBlood"), Is.Null);
            Assert.That(type.GetProperty("AimAssist"), Is.Null);
            Assert.That(type.GetProperty("GyroAimOnly"), Is.Null);
            Assert.That(type.GetMethod("IsGyroActive"), Is.Null);
        }
    }
}

using System;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] AircraftTypes =
        {
            typeof(AircraftAeroSettings),
            typeof(AircraftAimSettings),
            typeof(AircraftControlScheme),
            typeof(AircraftControlSurface),
            typeof(AircraftDamageSettings),
            typeof(AircraftDefinition),
            typeof(AircraftEffects),
            typeof(AircraftEffectsSettings),
            typeof(AircraftEvents),
            typeof(AircraftGroundSettings),
            typeof(AircraftPartBrokenInfo),
            typeof(AircraftPartDamage),
            typeof(AircraftStickControlScheme),
            typeof(AircraftStickLog),
            typeof(AircraftStickSettings),
            typeof(AircraftWarningSettings),
            typeof(AircraftWheels),
            typeof(BotAircraftPilot),
            typeof(BotAircraftPilotLog),
            typeof(BotAircraftPilotSettings),
            typeof(IAircraftConditionSource),
            typeof(IAircraftGroundSource),
            typeof(SimpleAircraftMotor),
        };

        [Test]
        public void TheAircraftPlugsIntoTheVehiclePorts()
        {
            Assert.That(typeof(IVehicleMotor).IsAssignableFrom(typeof(SimpleAircraftMotor)), Is.True);
            Assert.That(typeof(IBotPilotedMotor).IsAssignableFrom(typeof(SimpleAircraftMotor)), Is.True);
            Assert.That(typeof(IBotPilot).IsAssignableFrom(typeof(BotAircraftPilot)), Is.True);
            Assert.That(typeof(INetVehicleParts).IsAssignableFrom(typeof(AircraftPartDamage)), Is.True);
            Assert.That(typeof(ScriptableObject).IsAssignableFrom(typeof(AircraftDefinition)), Is.True);
            Assert.That(typeof(ScriptableObject).IsAssignableFrom(typeof(BotAircraftPilotSettings)), Is.True);
        }
    }
}

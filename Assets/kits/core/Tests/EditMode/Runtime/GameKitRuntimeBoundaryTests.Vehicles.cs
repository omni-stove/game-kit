using System;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] VehicleTypes =
        {
            typeof(BailOutSettings),
            typeof(BoatDefinition),
            typeof(BotVehicleDriver),
            typeof(BotVehicleDriverSettings),
            typeof(CarControlScheme),
            typeof(CarWheel),
            typeof(HelicopterControlScheme),
            typeof(HelicopterDefinition),
            typeof(HorseControlScheme),
            typeof(HorseDefinition),
            typeof(HorseGaitAnimator),
            typeof(IBotPilot),
            typeof(IBotPilotedMotor),
            typeof(INetVehicleParts),
            typeof(IVehicleControlScheme),
            typeof(IVehicleControlSchemeReset),
            typeof(IVehicleHull),
            typeof(IVehicleImpactTarget),
            typeof(IVehicleInputSink),
            typeof(IVehicleInstaller),
            typeof(IVehicleMotor),
            typeof(IVehicleRider),
            typeof(IVehicleSeatInputFilter),
            typeof(IVehicleTopSpeed),
            typeof(RiderVisibility),
            typeof(SceneWaterVolumes),
            typeof(SimpleBoatMotor),
            typeof(SimpleCarMotor),
            typeof(SimpleHelicopterMotor),
            typeof(SimpleHorseMotor),
            typeof(Vehicle),
            typeof(VehicleControlSchemes),
            typeof(VehicleDamageEffects),
            typeof(VehicleDefinition),
            typeof(VehicleDefinitionException),
            typeof(VehicleHealthHull),
            typeof(VehicleImpactDamage),
            typeof(VehicleInstallers),
            typeof(VehicleMotorLink),
            typeof(VehiclePart),
            typeof(VehicleRoute),
            typeof(VehicleSeat),
            typeof(VehicleSeatInput),
        };

        [Test]
        public void TheVehicleTakesItsHealthAndGenreAddOnsThroughPorts()
        {
            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(Vehicle)), Is.True);
            Assert.That(typeof(Vehicle).GetProperty(nameof(Vehicle.Hull)).PropertyType, Is.EqualTo(typeof(IVehicleHull)));
            Assert.That(typeof(IVehicleHull).IsAssignableFrom(typeof(VehicleHealthHull)), Is.True);
            Assert.That(typeof(IVehicleInstaller).IsInterface, Is.True);
            Assert.That(typeof(IVehicleImpactTarget).IsInterface, Is.True);
            Assert.That(typeof(ScriptableObject).IsAssignableFrom(typeof(VehicleDefinition)), Is.True);
            Assert.That(typeof(ScriptableObject).IsAssignableFrom(typeof(BotVehicleDriverSettings)), Is.True);
        }
    }
}

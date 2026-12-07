using System;
using System.Reflection;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] VehiclesTypes =
        {
            typeof(BailOutSpec),
            typeof(BailOutVerdict),
            typeof(BoatHull),
            typeof(BoatHullCommand),
            typeof(BoatHullState),
            typeof(BoatSpec),
            typeof(CarDrive),
            typeof(CarDriveCommand),
            typeof(CarSpec),
            typeof(HelicopterFlight),
            typeof(HelicopterFlightCommand),
            typeof(HelicopterSpec),
            typeof(HorseGait),
            typeof(HorseSpec),
            typeof(HorseStride),
            typeof(MapVehicle),
            typeof(MapVehicleHullBox),
            typeof(MapVehicleSeat),
            typeof(VehicleBoardHint),
            typeof(VehicleCameraView),
            typeof(VehicleDamageStage),
            typeof(VehicleDriveCheck),
            typeof(VehicleDriveSpec),
            typeof(VehicleDurability),
            typeof(VehicleDurabilitySpec),
            typeof(VehicleImpactSpec),
            typeof(VehicleLeaveReason),
            typeof(VehicleLog),
            typeof(VehicleMotorInput),
            typeof(VehicleMoveRejection),
            typeof(VehiclePartSpec),
            typeof(VehiclePose),
            typeof(VehicleRouteCommand),
            typeof(VehicleRouteFollower),
            typeof(VehicleRoutePhase),
            typeof(VehicleRouteSpec),
            typeof(VehicleSeatPose),
            typeof(VehicleSeatRole),
            typeof(VehicleSeatSpec),
            typeof(VehicleSeatTransition),
            typeof(VehicleSeatTransitionKind),
            typeof(VehicleSeating),
            typeof(VehicleSpec),
            typeof(VehicleSpeedFieldOfViewSpec),
            typeof(VehicleWreckBlast),
        };

        [Test]
        public void TheSeatPositionCheckIsPublicForGenreKits()
        {
            var found = typeof(MapVehicleSeat).GetMethod(nameof(MapVehicleSeat.RequireFinite), BindingFlags.Public | BindingFlags.Static);

            Assert.That(found, Is.Not.Null);
        }
    }
}

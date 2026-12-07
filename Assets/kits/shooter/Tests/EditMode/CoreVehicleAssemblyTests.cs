using System;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;
using Shooter.Core;

namespace Shooter.Tests.EditMode
{
    // dotnet の Shooter.Core は Core/Vehicle も 1 つのアセンブリにまとめてビルドするので、アセンブリの境目は Unity のテストでだけ確かめる
    public sealed class CoreVehicleAssemblyTests
    {
        private const string VehicleAssembly = "Shooter.Core.Vehicle";
        private const string CoreAssembly = "Shooter.Core";
        private const string KitAssembly = "GameKit.Core";

        private static readonly Type[] _vehicleTypes =
        {
            typeof(CountermeasureFlare),
            typeof(CountermeasurePod),
            typeof(CountermeasureSpec),
            typeof(CountermeasureVerdict),
            typeof(MapVehicleArms),
            typeof(MapVehicleCountermeasures),
            typeof(MountedGunEnemyBehavior),
            typeof(MountedGunLeaveCause),
            typeof(MountedGunLog),
            typeof(MountedGunOrder),
            typeof(MountedGunShape),
            typeof(NetMapVehicles),
            typeof(VehicleCombatLog),
            typeof(VehicleCombatSpec),
            typeof(VehicleSeatFiring),
            typeof(VehicleWeaponAim),
            typeof(VehicleWeaponSpec),
        };

        // 乗り物の計算のうちジャンルを問わない部分は game-kit の core へ移した。
        private static readonly Type[] _kitVehicleTypes =
        {
            typeof(MapVehicle),
            typeof(VehiclePose),
            typeof(VehicleSeating),
            typeof(VehicleSpec),
            typeof(IWaterVolumes),
            typeof(VehicleLog),
            typeof(VehicleWreckBlast),
        };

        [TestCaseSource(nameof(_vehicleTypes))]
        public void VehicleType_LivesInTheVehicleAssembly_UnderTheCoreNamespace(Type type)
        {
            Assert.That(type.Assembly.GetName().Name, Is.EqualTo(VehicleAssembly));
            Assert.That(type.Namespace, Is.EqualTo("Shooter.Core"), "the namespace stays so code using these types does not change");
        }

        [TestCaseSource(nameof(_kitVehicleTypes))]
        public void GenreNeutralVehicleType_LivesInTheGameKitCore(Type type)
        {
            Assert.That(type.Assembly.GetName().Name, Is.EqualTo(KitAssembly));
            Assert.That(type.Namespace, Is.EqualTo(KitAssembly));
        }

        [Test]
        public void TheVehiclePoseHistoryIsGone()
        {
            Assert.That(typeof(VehicleCombatSpec).Assembly.GetType("Shooter.Core.VehiclePoseHistory"), Is.Null);
            Assert.That(typeof(MountedGunUseSpec).Assembly.GetType("Shooter.Core.VehiclePoseHistory"), Is.Null);
        }

        [Test]
        public void CoreAssembly_NoLongerHoldsTheVehicleTypes()
        {
            var core = typeof(MountedGunUseSpec).Assembly;
            Assert.That(core.GetName().Name, Is.EqualTo(CoreAssembly));
            foreach (var type in _vehicleTypes)
            {
                Assert.That(core.GetType(type.FullName), Is.Null, type.FullName);
            }
        }

        [Test]
        public void MountedGunUseSpec_StaysInCore_ForTheBotSettings()
        {
            Assert.That(typeof(MountedGunUseSpec).Assembly.GetName().Name, Is.EqualTo(CoreAssembly));
        }

        [Test]
        public void CoreAssembly_DoesNotReferenceTheVehicleAssembly()
        {
            var references = typeof(MountedGunUseSpec).Assembly.GetReferencedAssemblies().Select(a => a.Name);
            Assert.That(references, Has.None.EqualTo(VehicleAssembly));
        }

        [Test]
        public void VehicleAssembly_BuildsOnlyOnCoreAndTheGameKit_WithoutTheEngine()
        {
            var references = typeof(VehicleCombatSpec).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();

            Assert.That(
                references.Where(n => n.StartsWith("Shooter.", StringComparison.Ordinal)).OrderBy(n => n, StringComparer.Ordinal),
                Is.EqualTo(new[] { CoreAssembly }));
            Assert.That(references, Does.Contain(KitAssembly));
            Assert.That(references, Does.Contain("GameKit.World"));
            Assert.That(references, Has.None.StartsWith("UnityEngine"));
            Assert.That(references, Has.None.StartsWith("UnityEditor"));
        }
    }
}

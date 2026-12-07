using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // エディタには他の kit の部品を足す口 (IVehicleInstaller) も読み込まれるので、一覧を空にしてから乗り物を作り、終わったら戻す。
    public sealed class VehicleHullTests
    {
        private static readonly VehicleSeatSpec[] _oneSeat = { new VehicleSeatSpec(VehicleSeatRole.Driver) };

        private readonly List<Object> _created = new List<Object>();
        private IReadOnlyList<IVehicleInstaller> _saved;

        [SetUp]
        public void SetUp()
        {
            _saved = VehicleInstallers.Installers;
            foreach (var installer in _saved)
            {
                VehicleInstallers.Unregister(installer);
            }
        }

        [TearDown]
        public void TearDown()
        {
            for (var i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                {
                    Object.DestroyImmediate(_created[i]);
                }
            }

            _created.Clear();
            foreach (var installer in VehicleInstallers.Installers)
            {
                VehicleInstallers.Unregister(installer);
            }

            foreach (var installer in _saved)
            {
                VehicleInstallers.Register(installer);
            }
        }

        [Test]
        public void WithoutAHullPartTheVehicleKeepsItsOwnHealth()
        {
            var vehicle = NewVehicle("Cart");
            vehicle.Configure(new VehicleSpec("cart", 100, _oneSeat));

            Assert.That(vehicle.Hull, Is.InstanceOf<VehicleHealthHull>());
            Assert.That(vehicle.Hull.Health, Is.EqualTo(100));
            Assert.That(vehicle.Hull.MaxHealth, Is.EqualTo(100));
            Assert.That(vehicle.DamageStage, Is.EqualTo(VehicleDamageStage.Intact));
            Assert.That(vehicle.IsDestroyed, Is.False);
        }

        [Test]
        public void DamageMovesTheStagesAndRunningOutWrecksItOnce()
        {
            var vehicle = NewVehicle("Cart");
            vehicle.Configure(new VehicleSpec("cart", 100, _oneSeat));
            var hull = (VehicleHealthHull)vehicle.Hull;
            var stages = new List<VehicleDamageStage>();
            var destroyed = 0;
            vehicle.DamageStageChanged += (_, stage) => stages.Add(stage);
            vehicle.Destroyed += _ => destroyed++;

            LogAssert.Expect(LogType.Log, "[Vehicle] 'Cart' damaged dmg=50 hp=50/100");
            Assert.That(hull.TakeDamage(50), Is.EqualTo(50));
            LogAssert.Expect(LogType.Log, "[Vehicle] 'Cart' damaged dmg=30 hp=20/100");
            Assert.That(hull.TakeDamage(30), Is.EqualTo(30));
            Assert.That(vehicle.IsDestroyed, Is.False);

            vehicle.TickDurability(1f);

            Assert.That(stages, Is.EqualTo(new[] { VehicleDamageStage.Smoking, VehicleDamageStage.Burning, VehicleDamageStage.Destroyed }));
            Assert.That(hull.Health, Is.Zero, "the fire burns the rest at 25 a second by default");
            Assert.That(vehicle.IsDestroyed, Is.True);
            Assert.That(vehicle.IsWrecked, Is.True);
            Assert.That(destroyed, Is.EqualTo(1));
            Assert.That(hull.TakeDamage(10), Is.Zero, "there is nothing left to take");
            Assert.That(destroyed, Is.EqualTo(1));
            Assert.That(vehicle.TickDurability(1f), Is.Zero, "a wreck no longer burns");
            Assert.Throws<ArgumentOutOfRangeException>(() => hull.TakeDamage(-1));
        }

        [Test]
        public void ConfiguringAgainRestoresTheHealthAndTheStage()
        {
            var vehicle = NewVehicle("Cart");
            var spec = new VehicleSpec("cart", 100, _oneSeat);
            vehicle.Configure(spec);
            ((VehicleHealthHull)vehicle.Hull).TakeDamage(60);
            Assert.That(vehicle.DamageStage, Is.EqualTo(VehicleDamageStage.Smoking));

            vehicle.Configure(new VehicleSpec("cart", 300, _oneSeat));

            Assert.That(vehicle.Hull.Health, Is.EqualTo(300));
            Assert.That(vehicle.Hull.MaxHealth, Is.EqualTo(300));
            Assert.That(vehicle.DamageStage, Is.EqualTo(VehicleDamageStage.Intact));
        }

        [Test]
        public void AHullPartOnTheVehicleTakesTheHealthAndTheParts()
        {
            var root = Track(new GameObject("Cart"));
            AddSeat(root);
            var hull = root.AddComponent<RecordingVehicleHull>();
            var engine = new GameObject("Engine").AddComponent<VehiclePart>();
            engine.transform.SetParent(root.transform, false);
            engine.PartId = "engine";
            var vehicle = root.AddComponent<Vehicle>();
            var parts = new List<(VehiclePart Part, int Damage)>();
            vehicle.PartDamaged += (_, part, damage) => parts.Add((part, damage));

            vehicle.Configure(new VehicleSpec("cart", 80, _oneSeat, parts: new[] { new VehiclePartSpec("engine", 2f) }));

            Assert.That(vehicle.Hull, Is.SameAs(hull));
            Assert.That(hull.BoundVehicle, Is.SameAs(vehicle));
            Assert.That(hull.BoundId, Is.EqualTo(VehicleSpec.DefaultId), "it is bound before the spec, with the Inspector values");
            Assert.That(hull.BoundMaxHealth, Is.EqualTo(VehicleSpec.DefaultMaxHealth));
            Assert.That(hull.ConfiguredSpec.Id, Is.EqualTo("cart"));
            Assert.That(hull.Parts, Is.EqualTo(new[] { (engine, 2f) }));

            vehicle.ReportPartDamage(engine, 7);
            Assert.That(parts, Is.EqualTo(new[] { (engine, 7) }));

            LogAssert.Expect(LogType.Log, "[Vehicle] 'Cart' damaged dmg=80 hp=0/80");
            hull.Hit(80);

            Assert.That(hull.DestroyedCount, Is.EqualTo(1), "the hull hears of it before the riders are put out");
            Assert.That(vehicle.IsDestroyed, Is.True);
            Assert.That(vehicle.IsWrecked, Is.True);
            vehicle.ReportPartDamage(engine, 7);
            Assert.That(parts.Count, Is.EqualTo(1), "a wreck reports no part damage");
        }

        [Test]
        public void TheFireIsHandedToTheHullPart()
        {
            var root = Track(new GameObject("Cart"));
            AddSeat(root);
            var hull = root.AddComponent<RecordingVehicleHull>();
            var vehicle = root.AddComponent<Vehicle>();
            vehicle.Configure(new VehicleSpec("cart", 100, _oneSeat));

            hull.Hit(80);
            vehicle.TickDurability(0.5f);

            Assert.That(hull.BurnDamage, Is.EqualTo(new[] { 12 }), "half a second at the default 25 a second");
        }

        [Test]
        public void InstallersRunInOrderOnceAndAFailingOneIsLoggedWithoutStoppingTheRest()
        {
            var calls = new List<string>();
            VehicleInstallers.Register(new LateInstaller(calls));
            VehicleInstallers.Register(new EarlyInstaller(calls));
            VehicleInstallers.Register(new FailingInstaller(calls));
            var vehicle = NewVehicle("Cart");

            LogAssert.Expect(LogType.Error, "[Vehicle] 'Cart' installer 'FailingInstaller' failed: boom");
            LogAssert.Expect(LogType.Exception, new Regex("boom"));
            vehicle.Configure(new VehicleSpec("cart", 100, _oneSeat));
            vehicle.Configure(new VehicleSpec("cart", 100, _oneSeat));

            Assert.That(calls, Is.EqualTo(new[] { "early", "failing", "late" }));
        }

        [Test]
        public void RegisteringTheSameKindAgainReplacesIt()
        {
            var first = new List<string>();
            var second = new List<string>();
            VehicleInstallers.Register(new EarlyInstaller(first));
            VehicleInstallers.Register(new EarlyInstaller(second));

            Assert.That(VehicleInstallers.Installers.Count, Is.EqualTo(1));
            NewVehicle("Cart").EnsureInitialized();
            Assert.That(first, Is.Empty);
            Assert.That(second, Is.EqualTo(new[] { "early" }));

            Assert.That(VehicleInstallers.Unregister(new EarlyInstaller(first)), Is.True);
            Assert.That(VehicleInstallers.Unregister(new EarlyInstaller(first)), Is.False);
            Assert.Throws<ArgumentNullException>(() => VehicleInstallers.Register(null));
            Assert.Throws<ArgumentNullException>(() => VehicleInstallers.Unregister(null));
            Assert.Throws<ArgumentNullException>(() => VehicleInstallers.Install(null));
        }

        [Test]
        public void TheBoatReadsTheSceneWaterUnlessItIsGivenItsOwn()
        {
            var saved = SceneWaterVolumes.Current;
            try
            {
                var sea = new FlatSea(2f);
                SceneWaterVolumes.Current = sea;
                var boat = Track(new GameObject("Boat")).AddComponent<SimpleBoatMotor>();

                Assert.That(boat.Water, Is.SameAs(sea));
                Assert.Throws<ArgumentNullException>(() => SceneWaterVolumes.Current = null);
                Assert.That(SceneWaterVolumes.Current, Is.SameAs(sea));

                boat.Water = NoWaterVolumes.Instance;
                Assert.That(boat.Water, Is.SameAs(NoWaterVolumes.Instance));
            }
            finally
            {
                SceneWaterVolumes.Current = saved;
            }
        }

        private Vehicle NewVehicle(string name)
        {
            var root = Track(new GameObject(name));
            AddSeat(root);
            return root.AddComponent<Vehicle>();
        }

        private static void AddSeat(GameObject root)
        {
            new GameObject("Seat").AddComponent<VehicleSeat>().transform.SetParent(root.transform, false);
        }

        private GameObject Track(GameObject gameObject)
        {
            _created.Add(gameObject);
            return gameObject;
        }

        private sealed class FlatSea : IWaterVolumes
        {
            private readonly float _height;

            public FlatSea(float height)
            {
                _height = height;
            }

            public float? SurfaceAt(System.Numerics.Vector3 position)
            {
                return _height;
            }
        }

        private sealed class EarlyInstaller : IVehicleInstaller
        {
            private readonly List<string> _calls;

            public EarlyInstaller(List<string> calls)
            {
                _calls = calls;
            }

            public int Order => -10;

            public void Install(Vehicle vehicle)
            {
                _calls.Add("early");
            }
        }

        private sealed class FailingInstaller : IVehicleInstaller
        {
            private readonly List<string> _calls;

            public FailingInstaller(List<string> calls)
            {
                _calls = calls;
            }

            public int Order => 0;

            public void Install(Vehicle vehicle)
            {
                _calls.Add("failing");
                throw new InvalidOperationException("boom");
            }
        }

        private sealed class LateInstaller : IVehicleInstaller
        {
            private readonly List<string> _calls;

            public LateInstaller(List<string> calls)
            {
                _calls = calls;
            }

            public int Order => 10;

            public void Install(Vehicle vehicle)
            {
                _calls.Add("late");
            }
        }
    }
}

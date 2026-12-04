using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using Shooter.Runtime;
using UnityEngine;
using UnityEngine.TestTools;
using DamageFalloff = Shooter.Core.DamageFalloff;
using DamageKinds = Shooter.Core.DamageKinds;
using HitZone = Shooter.Core.HitZone;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    public sealed class DamageableResistanceTests
    {
        private static readonly string[] _types = { "physical", "fire" };

        private GameObject _host;
        private Damageable _damageable;

        [SetUp]
        public void SetUp()
        {
            _host = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            _damageable = _host.AddComponent<Damageable>();
            _damageable.Initialize("target", 100);
            _damageable.DamageTypes = new DamageTypeSpec(_types);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
        }

        [Test]
        public void ATargetWithoutResistancesTakesTheSameDamageForEveryType()
        {
            Assert.That(_damageable.ApplyHit(25, HitZone.Body, 0f, DamageFalloff.None), Is.EqualTo(25));
            Assert.That(_damageable.ApplyHit(25, HitZone.Head, 0f, DamageFalloff.None), Is.EqualTo(50));
            Assert.That(_damageable.ApplyResolvedHit(7, HitZone.Limb, null, null, DamageKinds.Bullet, "fire"), Is.EqualTo(7));
            Assert.That(_damageable.Health.Current, Is.EqualTo(100 - 25 - 50 - 7));
        }

        [Test]
        public void AMultiplierScalesOnlyItsOwnType()
        {
            _damageable.Resistances = Set(new DamageResistance("fire", DamageResistanceKind.Multiplier, 0.5f));

            // 部位の倍率 (頭 2 倍) を掛けた後に耐性を当てる: 15 × 2 = 30 → 火は 15。
            Assert.That(_damageable.ApplyHit(15, HitZone.Head, 0f, DamageFalloff.None, damageTypeId: "fire"), Is.EqualTo(15));
            Assert.That(_damageable.ApplyHit(15, HitZone.Head, 0f, DamageFalloff.None), Is.EqualTo(30), "the default type is physical");
            Assert.That(_damageable.Health.Current, Is.EqualTo(55));
        }

        [Test]
        public void AResistanceToTheDefaultTypeReducesAWeaponWithoutAType()
        {
            _damageable.Resistances = Set(new DamageResistance("physical", DamageResistanceKind.Reduction, 4f));

            Assert.That(_damageable.ApplyResolvedHit(10, HitZone.Body, null, null, DamageKinds.Bullet), Is.EqualTo(6));
            Assert.That(_damageable.ApplyResolvedHit(10, HitZone.Body, null, null, DamageKinds.Bullet, string.Empty), Is.EqualTo(6));
            Assert.That(_damageable.ApplyResolvedHit(3, HitZone.Body, null, null, DamageKinds.Bullet), Is.Zero, "a reduction larger than the hit stops it");
            Assert.That(_damageable.Health.Current, Is.EqualTo(88));
        }

        [Test]
        public void DamageWithoutATypeIsNotReduced()
        {
            _damageable.Resistances = Set(new DamageResistance("physical", DamageResistanceKind.Multiplier, 0f));

            _damageable.TakeDamage(30);
            Assert.That(_damageable.TakeDamage(20, null, null, DamageKinds.Environment), Is.EqualTo(20));
            Assert.That(_damageable.Health.Current, Is.EqualTo(50));

            LogAssert.Expect(LogType.Log, "[Combat] target died id=target");
            _damageable.Kill();
            Assert.That(_damageable.IsDead, Is.True, "Kill ignores the resistances");
        }

        [Test]
        public void TheReportedAndReturnedAmountsAreAfterTheResistance()
        {
            _damageable.Resistances = Set(new DamageResistance("physical", DamageResistanceKind.Multiplier, 0.5f));
            var reports = new List<DamageReport>();
            _damageable.Damaged += (_, report) => reports.Add(report);
            var hitbox = _host.AddComponent<Hitbox>();
            hitbox.Initialize(HitZone.Body, _damageable);
            var hits = new List<int>();
            hitbox.Hit += (_, dealt) => hits.Add(dealt);

            Assert.That(hitbox.ApplyResolvedHit(40, null, null, DamageKinds.Bullet), Is.EqualTo(20));
            Assert.That(_damageable.TakeDamage(10, null, null, DamageKinds.Explosion, string.Empty), Is.EqualTo(5));

            Assert.That(hits, Is.EqualTo(new[] { 20 }));
            Assert.That(reports.Count, Is.EqualTo(2));
            Assert.That(reports[0].Amount, Is.EqualTo(20));
            Assert.That(reports[1].Amount, Is.EqualTo(5));
            Assert.That(_damageable.Health.Current, Is.EqualTo(75));
        }

        [Test]
        public void AnUnknownTypeIsLoggedOnceAndTakenWithoutResistances()
        {
            _damageable.Resistances = Set(new DamageResistance("fire", DamageResistanceKind.Multiplier, 0f));

            LogAssert.Expect(LogType.Error, new Regex(@"^\[Combat\] id=target took damage of type 'poison' without resistances: .*poison"));
            Assert.That(_damageable.ApplyResolvedHit(10, HitZone.Body, null, null, DamageKinds.Bullet, "poison"), Is.EqualTo(10));
            Assert.That(_damageable.ApplyResolvedHit(10, HitZone.Body, null, null, DamageKinds.Bullet, "poison"), Is.EqualTo(10));

            LogAssert.NoUnexpectedReceived();
            Assert.That(_damageable.Health.Current, Is.EqualTo(80));
        }

        [Test]
        public void ResistDoesNotTouchHealth()
        {
            _damageable.Resistances = Set(new DamageResistance("fire", DamageResistanceKind.Multiplier, 0.25f));

            // 10 × 0.25 = 2.5 → 既定の丸め (Nearest) で 3。
            Assert.That(_damageable.Resist(10, "fire"), Is.EqualTo(3));
            Assert.That(_damageable.Resist(10, null), Is.EqualTo(10));
            Assert.That(_damageable.Health.Current, Is.EqualTo(100));
            Assert.Throws<ArgumentOutOfRangeException>(() => _damageable.Resist(-1, "fire"));
        }

        [Test]
        public void TheSerializedResistancesAreReadBack()
        {
            _damageable.Resistances = Set(
                new DamageResistance("fire", DamageResistanceKind.Multiplier, 0.5f),
                new DamageResistance("fire", DamageResistanceKind.Reduction, 2f));

            var copy = Object.Instantiate(_host).GetComponent<Damageable>();
            try
            {
                copy.DamageTypes = new DamageTypeSpec(_types);
                Assert.That(copy.Resistances.Resistances.Count, Is.EqualTo(2));

                // 倍率を掛けてから引く: 20 × 0.5 − 2 = 8。
                Assert.That(copy.Resist(20, "fire"), Is.EqualTo(8));
            }
            finally
            {
                Object.DestroyImmediate(copy.gameObject);
            }
        }

        [Test]
        public void AResistanceFromAStatIsRefused()
        {
            var fromStat = Set(new DamageResistance("fire", DamageResistanceKind.Multiplier, 1f, "fireResist"));

            Assert.Throws<ArgumentException>(() => _damageable.Resistances = fromStat);
            Assert.Throws<ArgumentNullException>(() => _damageable.Resistances = null);
        }

        [Test]
        public void TheEnemyDefinitionReadsItsResistances()
        {
            var definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            try
            {
                definition.Resistances = new[] { new DamageResistanceSettings("fire", DamageResistanceKind.Multiplier, 0.5f) };

                var resistances = definition.ToResistances();

                Assert.That(resistances.Resistances.Count, Is.EqualTo(1));
                Assert.That(resistances.Find("fire", DamageResistanceKind.Multiplier).Value, Is.EqualTo(0.5f));

                definition.Resistances = new[] { new DamageResistanceSettings(" ", DamageResistanceKind.Multiplier, 0.5f) };
                Assert.Throws<EnemyDefinitionException>(() => definition.ToResistances());

                definition.Resistances = null;
                Assert.That(definition.ToResistances().Resistances, Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(definition);
            }
        }

        private static DamageResistanceSet Set(params DamageResistance[] resistances)
        {
            return new DamageResistanceSet(resistances);
        }
    }
}

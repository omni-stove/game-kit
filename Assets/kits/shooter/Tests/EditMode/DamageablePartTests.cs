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
    public sealed class DamageablePartTests
    {
        private static readonly string[] _types = { "physical", "fire" };
        private static readonly string[] _onlyTail = { "tail" };

        private GameObject _host;
        private Damageable _damageable;
        private Hitbox _tail;
        private Hitbox _body;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("Target");
            _damageable = _host.AddComponent<Damageable>();
            _damageable.Initialize("target", 1000);
            _damageable.DamageTypes = new DamageTypeSpec(_types);
            _damageable.Parts = new DamagePartSet(new[] { new DamagePart("tail", 0.5f, 20, 2f), new DamagePart("horn", 3f) });
            _tail = AddHitbox("Tail", "tail");
            _body = AddHitbox("Body", string.Empty);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
        }

        [Test]
        public void AHitboxWithAPartIdScalesTheDamageByThePart()
        {
            Assert.That(_tail.ApplyHit(10, 0f, DamageFalloff.None), Is.EqualTo(5));
            Assert.That(_body.ApplyHit(10, 0f, DamageFalloff.None), Is.EqualTo(10), "a hitbox without a part takes no part multiplier");
            Assert.That(_damageable.Health.Current, Is.EqualTo(1000 - 5 - 10));
        }

        [Test]
        public void APartBreaksAndThenTakesItsBrokenMultiplier()
        {
            var broken = new List<string>();
            _damageable.PartBroken += (_, partId) => broken.Add(partId);

            // 40 × 0.5 = 20 で耐久 20 を削り切る。
            LogAssert.Expect(LogType.Log, "[Combat] part broken id=target part=tail");
            Assert.That(_tail.ApplyHit(40, 0f, DamageFalloff.None), Is.EqualTo(20));
            Assert.That(_damageable.PartTracker.IsBroken("tail"), Is.True);
            Assert.That(broken, Is.EqualTo(_onlyTail));

            Assert.That(_tail.ApplyHit(10, 0f, DamageFalloff.None), Is.EqualTo(20));
            Assert.That(broken.Count, Is.EqualTo(1), "a broken part does not break again");
        }

        [Test]
        public void ThePartMultiplierComesBeforeTheResistance()
        {
            _damageable.Resistances = new DamageResistanceSet(new[] { new DamageResistance("fire", DamageResistanceKind.Reduction, 4f) });
            var horn = AddHitbox("Horn", "horn");

            // 10 × 3 − 4 = 26
            Assert.That(horn.ApplyHit(10, 0f, DamageFalloff.None, damageTypeId: "fire"), Is.EqualTo(26));
        }

        [Test]
        public void TheReportCarriesThePart()
        {
            var reports = new List<DamageReport>();
            _damageable.Damaged += (_, report) => reports.Add(report);

            _tail.ApplyHit(10, 0f, DamageFalloff.None);
            _body.ApplyHit(10, 0f, DamageFalloff.None);

            Assert.That(reports[0].PartId, Is.EqualTo("tail"));
            Assert.That(reports[1].PartId, Is.Null);
        }

        [Test]
        public void DamageWithoutATypeLeavesThePartsAlone()
        {
            _damageable.TakeDamage(500, null, null, DamageKinds.Environment);

            Assert.That(_damageable.PartTracker.Remaining("tail"), Is.EqualTo(20));
        }

        [Test]
        public void ResettingTheHealthMendsTheParts()
        {
            LogAssert.Expect(LogType.Log, "[Combat] part broken id=target part=tail");
            _tail.ApplyHit(40, 0f, DamageFalloff.None);

            _damageable.ResetHealth();

            Assert.That(_damageable.PartTracker.IsBroken("tail"), Is.False);
            Assert.That(_damageable.PartTracker.Remaining("tail"), Is.EqualTo(20));
        }

        [Test]
        public void AnUnknownPartIsReportedOnceAndTakesNoPartMultiplier()
        {
            var unknown = AddHitbox("Wing", "wing");

            LogAssert.Expect(LogType.Error, new Regex(@"^\[Combat\] id=target was hit on the part 'wing', which is not in its parts"));
            Assert.That(unknown.ApplyHit(10, 0f, DamageFalloff.None), Is.EqualTo(10));
            Assert.That(unknown.ApplyHit(10, 0f, DamageFalloff.None), Is.EqualTo(10));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ResistLeavesTheHealthAndTheDurabilityAlone()
        {
            Assert.That(_damageable.Resist(40, null, "tail"), Is.EqualTo(20));
            Assert.That(_damageable.Health.Current, Is.EqualTo(1000));
            Assert.That(_damageable.PartTracker.Remaining("tail"), Is.EqualTo(20));
        }

        [Test]
        public void TwoTargetsKeepTheirOwnBrokenParts()
        {
            var other = new GameObject("Other");
            try
            {
                var otherDamageable = other.AddComponent<Damageable>();
                otherDamageable.Initialize("other", 1000);
                otherDamageable.Parts = _damageable.Parts;

                LogAssert.Expect(LogType.Log, "[Combat] part broken id=target part=tail");
                _tail.ApplyHit(40, 0f, DamageFalloff.None);

                Assert.That(otherDamageable.PartTracker.IsBroken("tail"), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(other);
            }
        }

        [Test]
        public void TwiceNamedPartsInTheInspectorAreReportedAndIgnored()
        {
            var other = new GameObject("Other");
            try
            {
                var otherDamageable = other.AddComponent<Damageable>();
                otherDamageable.Initialize("other", 1000);
                SetParts(otherDamageable, new[] { new DamagePartSettings("tail", 2f), new DamagePartSettings("tail", 3f) });

                LogAssert.Expect(LogType.Error, new Regex(@"^\[Combat\] id=other has invalid parts: "));
                Assert.That(otherDamageable.PartTracker.Parts.Parts, Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(other);
            }
        }

        [Test]
        public void TheSettingsRoundTripThroughTheCoreSet()
        {
            var settings = DamagePartSettings.From(_damageable.Parts);

            Assert.That(settings.Length, Is.EqualTo(2));
            Assert.That(settings[0].Id, Is.EqualTo("tail"));
            Assert.That(settings[0].Multiplier, Is.EqualTo(0.5f));
            Assert.That(settings[0].Durability, Is.EqualTo(20));
            Assert.That(settings[0].BrokenMultiplier, Is.EqualTo(2f));

            var set = DamagePartSettings.ToSet(settings);
            Assert.That(set.Find("horn").Multiplier, Is.EqualTo(3f));
            Assert.That(new DamagePartSettings("arm", 0.5f, 5).ToSpec().BrokenMultiplier, Is.EqualTo(0.5f), "a negative broken multiplier keeps the multiplier");
            Assert.That(DamagePartSettings.ToSet(Array.Empty<DamagePartSettings>()), Is.SameAs(DamagePartSet.None));
            Assert.Throws<ArgumentException>(() => DamagePartSettings.ToSet(new DamagePartSettings[] { null }));
            Assert.Throws<ArgumentNullException>(() => _damageable.Parts = null);
        }

        private Hitbox AddHitbox(string name, string partId)
        {
            var part = new GameObject(name);
            part.transform.SetParent(_host.transform, false);
            var hitbox = part.AddComponent<Hitbox>();
            hitbox.Initialize(HitZone.Body, _damageable, partId);
            return hitbox;
        }

        // Inspector で書いた値を置き換えるのと同じにするため、Parts の setter (書く前に断る) を通さずに入れる。
        private static void SetParts(Damageable damageable, DamagePartSettings[] parts)
        {
            typeof(Damageable)
                .GetField("_parts", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(damageable, parts);
        }
    }
}

using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using Shooter.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    public sealed class OfflineParticipantsTests
    {
        private readonly List<Object> _created = new List<Object>();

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
        }

        [Test]
        public void TheNameIsTheDamageablesIdNotTheObjectsName()
        {
            var body = Create("EnemyRifleman(Clone)", null);
            body.AddComponent<Damageable>().Initialize("B1", 100);

            Assert.That(new OfflineParticipants().TryGet(CombatEvents.OfflineId(body), out var participant), Is.True);
            Assert.That(participant.Name, Is.EqualTo("B1"));
            Assert.That(participant.IsLocal, Is.False);
        }

        [Test]
        public void AHeldWeaponIsTheSamePersonAsTheBodyAboveIt()
        {
            var body = Create("PlayerArt", null);
            body.AddComponent<Damageable>().Initialize("P1", 100);
            var gun = Create("Rifle(Clone)", Create("Camera", body.transform).transform);

            Assert.That(new OfflineParticipants().TryGet(CombatEvents.OfflineId(gun), out var participant), Is.True);
            Assert.That(participant.Name, Is.EqualTo("P1"));
        }

        [Test]
        public void TheShooterAboveTheBodyIsFoundThroughItsChildren()
        {
            var shooter = Create("EnemyShooter", null);
            Create("Body", shooter.transform).AddComponent<Damageable>().Initialize("B2", 100);

            Assert.That(new OfflineParticipants().TryGet(CombatEvents.OfflineId(shooter), out var participant), Is.True);
            Assert.That(participant.Name, Is.EqualTo("B2"));
        }

        [Test]
        public void AnObjectWithoutADamageableIsNotAParticipantByItsName()
        {
            var thing = Create("Airstrike(Clone)", null);

            Assert.That(new OfflineParticipants().TryGet(CombatEvents.OfflineId(thing), out var participant), Is.False);
            Assert.That(participant.Name, Is.Empty);
            Assert.That(OfflineParticipants.DamageableOf(null), Is.Null);
        }

        private GameObject Create(string name, Transform parent)
        {
            var go = new GameObject(name);
            _created.Add(go);
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }

            return go;
        }
    }
}

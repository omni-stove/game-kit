using System.Collections.Generic;
using System.Reflection;
using Shooter.Core;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Shooter.Tests.EditMode
{
    // 人型のリグで体が傾くことは GameKit.Runtime の HumanRigTests が確かめる。
    public sealed class CharacterHitRecoilTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            GameContent.Use(null);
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
        public void TheDefaultSettingsAttachNothingAndHoldTheTunedValues()
        {
            var settings = Track(ScriptableObject.CreateInstance<CharacterHitRecoilSettings>());

            Assert.That(settings.AttachToCharacters, Is.False);
            Assert.That(settings.DegreesPerDamage, Is.EqualTo(0.35f));
            Assert.That(settings.MaxHitDegrees, Is.EqualTo(14f));
            Assert.That(settings.HeadShare, Is.EqualTo(0.4f));
            Assert.That(settings.HeadHitTorsoShare, Is.EqualTo(0.3f));
            Assert.That(settings.StaggerWeight, Is.EqualTo(0.4f));
            Assert.That(settings.DegreesFor(20), Is.EqualTo(7f).Within(1e-4f));
            Assert.That(settings.DegreesFor(100), Is.EqualTo(14f));
            Assert.That(settings.DegreesFor(-5), Is.EqualTo(0f));
        }

        [Test]
        public void ItAttachesOnlyWhenTheSettingsTurnItOn()
        {
            var content = Track(ScriptableObject.CreateInstance<GameContent>());
            GameContent.Use(content);
            var settings = Track(ScriptableObject.CreateInstance<CharacterHitRecoilSettings>());
            content.CharacterHitRecoil = settings;
            var character = Track(new GameObject("Body")).AddComponent<CharacterAnimator>();

            Assert.That(CharacterHitRecoil.AttachIfEnabled(character), Is.False);
            settings.AttachToCharacters = true;
            Assert.That(CharacterHitRecoil.AttachIfEnabled(character), Is.True);
            Assert.That(CharacterHitRecoil.AttachIfEnabled(character), Is.False, "it is not attached twice");
        }

        [Test]
        public void ItRunsBetweenTheAnimatorAndTheLook()
        {
            var animator = typeof(CharacterAnimator).GetCustomAttribute<DefaultExecutionOrder>().order;
            var recoil = typeof(CharacterHitRecoil).GetCustomAttribute<DefaultExecutionOrder>().order;
            var look = typeof(CharacterLook).GetCustomAttribute<DefaultExecutionOrder>().order;

            Assert.That(recoil, Is.GreaterThan(animator));
            Assert.That(recoil, Is.LessThan(look));
            Assert.That(
                typeof(CharacterHitRecoil).GetMethod("Update", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic),
                Is.Null,
                "it must restore after the hold has restored in Update");
        }

        [Test]
        public void ThePushFollowsTheShotThenTheShooterAndIgnoresDamageWithoutEither()
        {
            var shot = new DamageReport(10, new Vector3(0f, 0f, 5f), HitZone.Body, new Vector3(2f, -1f, 0f), DamageKinds.Other);
            var fromShooter = new DamageReport(10, new Vector3(0f, 0f, 5f));
            var fall = new DamageReport(10, null);
            var fromAbove = new DamageReport(10, null, HitZone.Body, Vector3.down, DamageKinds.Other);

            Assert.That(Vector3.Distance(CharacterHitRecoil.PushDirection(shot, Vector3.zero).Value, Vector3.right), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(CharacterHitRecoil.PushDirection(fromShooter, Vector3.zero).Value, Vector3.back), Is.LessThan(1e-4f));
            Assert.That(CharacterHitRecoil.PushDirection(fall, Vector3.zero), Is.Null);
            Assert.That(CharacterHitRecoil.PushDirection(fromAbove, Vector3.zero), Is.Null);
        }

        [Test]
        public void ABodyWithoutARigDoesNothing()
        {
            var recoil = Track(new GameObject("Body")).AddComponent<CharacterHitRecoil>();

            Assert.DoesNotThrow(() => recoil.Refresh(0.016f));
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}

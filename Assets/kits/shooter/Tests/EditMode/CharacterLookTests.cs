using System.Collections.Generic;
using System.Reflection;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Shooter.Tests.EditMode
{
    // 人型のリグで頭が向くことは GameKit.Runtime の HumanRigTests が確かめる。
    public sealed class CharacterLookTests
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
            var settings = Track(ScriptableObject.CreateInstance<CharacterLookSettings>());

            Assert.That(settings.AttachToCharacters, Is.False);
            Assert.That(settings.Look, Is.Null);
            Assert.That(settings.WeaponHeldWeight, Is.EqualTo(0.5f));
            Assert.That(settings.AimWeight, Is.EqualTo(0f));
        }

        [Test]
        public void ItAttachesOnlyWhenTheSettingsTurnItOn()
        {
            var content = Track(ScriptableObject.CreateInstance<GameContent>());
            GameContent.Use(content);
            var settings = Track(ScriptableObject.CreateInstance<CharacterLookSettings>());
            content.CharacterLook = settings;
            var character = Track(new GameObject("Body")).AddComponent<CharacterAnimator>();

            Assert.That(CharacterLook.AttachIfEnabled(character), Is.False);
            settings.AttachToCharacters = true;
            Assert.That(CharacterLook.AttachIfEnabled(character), Is.True);
            Assert.That(CharacterLook.AttachIfEnabled(character), Is.False, "it is not attached twice");
            Assert.That(CharacterLook.AttachIfEnabled(null), Is.False);
        }

        [Test]
        public void ItRunsAfterTheAnimatorAndBeforeTheWeaponHold()
        {
            var animator = typeof(CharacterAnimator).GetCustomAttribute<DefaultExecutionOrder>().order;
            var look = typeof(CharacterLook).GetCustomAttribute<DefaultExecutionOrder>().order;
            var hold = typeof(CharacterWeaponHold).GetCustomAttribute<DefaultExecutionOrder>().order;

            Assert.That(look, Is.GreaterThan(animator));
            Assert.That(look, Is.LessThan(hold));
            Assert.That(
                typeof(CharacterLook).GetMethod("Update", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic),
                Is.Null,
                "it must restore after the hold has restored in Update");
        }

        [Test]
        public void ABodyWithoutARigDoesNothing()
        {
            var look = Track(new GameObject("Body")).AddComponent<CharacterLook>();
            look.LookAt(Vector3.forward);

            Assert.DoesNotThrow(() => look.Refresh(0.016f));
            Assert.That(look.Weight, Is.EqualTo(0f));
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}

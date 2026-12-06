using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Shooter.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // 人型のリグで足を残して腰を動かすことは GameKit.Runtime の HumanRigTests が、高さの追い方は StepHeightTrackerTests が確かめる。
    public sealed class CharacterStepSmoothingTests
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
        public void TheDefaultSettingsDoNotSmoothSteps()
        {
            Assert.That(Track(ScriptableObject.CreateInstance<CharacterFootPlacementSettings>()).SmoothStepHeight, Is.False);
        }

        [Test]
        public void ItAttachesOnlyWhenTheSettingsTurnItOn()
        {
            var content = Track(ScriptableObject.CreateInstance<GameContent>());
            GameContent.Use(content);
            var settings = Track(ScriptableObject.CreateInstance<CharacterFootPlacementSettings>());
            content.CharacterFootPlacement = settings;
            var character = Track(new GameObject("Body")).AddComponent<CharacterAnimator>();

            Assert.That(CharacterStepSmoothing.AttachIfEnabled(character), Is.False);
            settings.SmoothStepHeight = true;
            Assert.That(CharacterStepSmoothing.AttachIfEnabled(character), Is.True);
            Assert.That(CharacterStepSmoothing.AttachIfEnabled(character), Is.False, "it is not attached twice");
            Assert.That(CharacterStepSmoothing.AttachIfEnabled(null), Is.False);
        }

        [Test]
        public void ItMovesTheHipsAfterTheFeetAreSetAndBeforeTheArmsBend()
        {
            var animator = typeof(CharacterAnimator).GetCustomAttribute<DefaultExecutionOrder>().order;
            var steps = typeof(CharacterStepSmoothing).GetCustomAttribute<DefaultExecutionOrder>().order;
            var hold = typeof(CharacterWeaponHold).GetCustomAttribute<DefaultExecutionOrder>().order;

            Assert.That(steps, Is.GreaterThan(animator));
            Assert.That(steps, Is.LessThan(hold));
        }

        [Test]
        public void ABodyWithoutARigDoesNotLift()
        {
            var body = Track(new GameObject("Body"));
            body.AddComponent<CharacterAnimator>();
            var steps = body.AddComponent<CharacterStepSmoothing>();

            Assert.DoesNotThrow(() => steps.Refresh(0.016f));
            Assert.That(steps.Lift, Is.EqualTo(0f));
            Assert.That(steps, Is.InstanceOf<ICharacterVisualLift>());
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}

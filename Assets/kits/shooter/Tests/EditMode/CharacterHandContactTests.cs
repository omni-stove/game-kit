using System;
using System.Collections.Generic;
using System.Reflection;
using Shooter.Core;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // 人型のリグで手が届くことは GameKit.Runtime の HumanRigTests が確かめる。
    public sealed class CharacterHandContactTests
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
            var settings = Track(ScriptableObject.CreateInstance<CharacterHandContactSettings>());

            Assert.That(settings.AttachToCharacters, Is.False);
            Assert.That(settings.UsesLedges, Is.True);
            Assert.That(settings.UsesLadders, Is.True);
            Assert.That(settings.LedgeHandSpacing, Is.EqualTo(0.5f));
            Assert.That(settings.LadderHandSpacing, Is.EqualTo(0.35f));
            Assert.That(settings.LadderHandHeight, Is.EqualTo(1.5f));
            Assert.That(settings.Elbow, Is.EqualTo(new Vector3(0.6f, -0.8f, -0.2f)));
            Assert.That(Track(new GameObject("Ladder")).AddComponent<Shooter.Runtime.Traversal.Ladder>().RungSpacing, Is.EqualTo(0f));
        }

        [Test]
        public void ItAttachesOnlyWhenTheSettingsTurnItOn()
        {
            var content = Track(ScriptableObject.CreateInstance<GameContent>());
            GameContent.Use(content);
            var settings = Track(ScriptableObject.CreateInstance<CharacterHandContactSettings>());
            content.CharacterHandContact = settings;
            var character = Track(new GameObject("Body")).AddComponent<CharacterAnimator>();

            Assert.That(CharacterHandContact.AttachIfEnabled(character), Is.False);
            settings.AttachToCharacters = true;
            Assert.That(CharacterHandContact.AttachIfEnabled(character), Is.True);
            Assert.That(CharacterHandContact.AttachIfEnabled(character), Is.False, "it is not attached twice");
        }

        [Test]
        public void ItRunsBetweenTheLookAndTheWeaponHold()
        {
            var look = typeof(CharacterLook).GetCustomAttribute<DefaultExecutionOrder>().order;
            var contact = typeof(CharacterHandContact).GetCustomAttribute<DefaultExecutionOrder>().order;
            var hold = typeof(CharacterWeaponHold).GetCustomAttribute<DefaultExecutionOrder>().order;

            Assert.That(contact, Is.GreaterThan(look));
            Assert.That(contact, Is.LessThan(hold));
            Assert.That(
                typeof(CharacterHandContact).GetMethod("Update", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic),
                Is.Null,
                "it must restore after the hold has restored in Update");
        }

        [TestCase(true, 0.25f)]
        [TestCase(false, -0.25f)]
        public void OnALedgeTheHandsLieOnEitherSideWithTheFingersIntoTheWall(bool right, float x)
        {
            var grip = TraversalHandGrips.Ledge(new Vector3(0f, 2f, 1f), Vector3.back, 0.5f, right);

            Assert.That(Vector3.Distance(grip.Position, new Vector3(x, 2f, 1f)), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(grip.Fingers, Vector3.forward), Is.LessThan(1e-4f));
            Assert.That(grip.Thumb.x, Is.EqualTo(right ? -1f : 1f).Within(1e-4f), "the thumbs point at each other");
        }

        [TestCase(0f, 1.6f, 1.2f)]
        [TestCase(0.4f, 1.6f, 2f)]
        [TestCase(0.8f, 2.4f, 2f)]
        public void OnALadderTheHandsTakeEveryOtherRungInTurn(float feet, float left, float right)
        {
            var span = new LadderSpan(System.Numerics.Vector3.Zero, System.Numerics.Vector3.UnitZ, 3f, 0.8f);

            Assert.That(TraversalHandGrips.TryLadder(span, 0.4f, feet, 1.5f, 0.35f, false, out var leftGrip), Is.True);
            Assert.That(TraversalHandGrips.TryLadder(span, 0.4f, feet, 1.5f, 0.35f, true, out var rightGrip), Is.True);

            Assert.That(leftGrip.Position.y, Is.EqualTo(left).Within(1e-4f));
            Assert.That(rightGrip.Position.y, Is.EqualTo(right).Within(1e-4f));
            Assert.That(rightGrip.Position.x, Is.EqualTo(0.175f).Within(1e-4f));
            Assert.That(leftGrip.Position.x, Is.EqualTo(-0.175f).Within(1e-4f));
        }

        [Test]
        public void ALadderWithoutRungsTakesNoHandsAndTheTopRungIsTheLast()
        {
            var span = new LadderSpan(System.Numerics.Vector3.Zero, System.Numerics.Vector3.UnitZ, 3f, 0.8f);

            Assert.That(TraversalHandGrips.TryLadder(span, 0f, 1f, 1.5f, 0.35f, true, out _), Is.False);
            Assert.That(TraversalHandGrips.TryLadder(span, 0.4f, 2.9f, 1.5f, 0.35f, true, out var grip), Is.True);
            Assert.That(grip.Position.y, Is.EqualTo(2.8f).Within(1e-4f));
        }

        [Test]
        public void ABodyWithoutARigDoesNothing()
        {
            var contact = Track(new GameObject("Body")).AddComponent<CharacterHandContact>();

            Assert.DoesNotThrow(() => contact.Refresh(0.016f));
            Assert.That(contact.LeftWeight, Is.EqualTo(0f));
            Assert.That(contact.RightWeight, Is.EqualTo(0f));
            Assert.Throws<ArgumentNullException>(() => contact.AddSource(null));
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}

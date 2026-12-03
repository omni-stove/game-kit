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
            Assert.That(settings.UsesSeats, Is.True);
            Assert.That(settings.UsesCover, Is.False);
            Assert.That(settings.CoverHandSpacing, Is.EqualTo(0.5f));
            Assert.That(settings.CoverHandHeight, Is.EqualTo(1.25f));
            Assert.That(settings.CoverLowHandHeight, Is.EqualTo(0.75f));
            Assert.That(settings.CoverTopMargin, Is.EqualTo(0.12f));
            Assert.That(settings.CoverPalmGap, Is.EqualTo(0.02f));
            Assert.That(settings.CoverFingerCurlDegrees, Is.EqualTo(5f));
            Assert.That(settings.CoverMaxAngleDegrees, Is.EqualTo(60f));
            Assert.That(settings.Knee, Is.EqualTo(new Vector3(0f, 0.5f, 1f)));
            Assert.That(settings.AnkleMeters, Is.EqualTo(0.1f));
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

        [TestCase(true, 0.25f)]
        [TestCase(false, -0.25f)]
        public void OnAWallThePalmsLieAgainstTheFaceWithTheFingersUp(bool right, float x)
        {
            var grip = TraversalHandGrips.Wall(new Vector3(0f, 0f, 1f), Vector3.back, 1.2f, 0.5f, 0.02f, right);

            Assert.That(Vector3.Distance(grip.Position, new Vector3(x, 1.2f, 0.98f)), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(grip.Fingers, Vector3.up), Is.LessThan(1e-4f));
            Assert.That(grip.Thumb.x, Is.EqualTo(right ? -1f : 1f).Within(1e-4f), "the thumbs point at each other");
        }

        [Test]
        public void ABodyThatHoldsNothingHoldsNothingWithTheLeftHand()
        {
            var hold = Track(new GameObject("Body")).AddComponent<CharacterWeaponHold>();

            Assert.That(hold.HoldsWithLeftHand, Is.False);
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
        public void ASeatHoldsNoPointsUntilTheyAreSet()
        {
            var seat = Track(new GameObject("Seat")).AddComponent<VehicleSeat>();
            Assert.That(seat.HandGrip(true), Is.Null);
            Assert.That(seat.HandGrip(false), Is.Null);
            Assert.That(seat.FootRest(true), Is.Null);
            Assert.That(seat.FootRest(false), Is.Null);

            var right = Track(new GameObject("Right")).transform;
            var left = Track(new GameObject("Left")).transform;
            seat.SetHandGrips(right, left);
            seat.SetFootRests(left, right);

            Assert.That(seat.HandGrip(true), Is.SameAs(right));
            Assert.That(seat.HandGrip(false), Is.SameAs(left));
            Assert.That(seat.FootRest(true), Is.SameAs(left));
            Assert.That(seat.FootRest(false), Is.SameAs(right));
        }

        [Test]
        public void ARiderKeepsTheirGunUnlessTheSeatHasAGripForTheRightHand()
        {
            var body = Track(new GameObject("Body"));
            var rider = body.AddComponent<VehicleTestRider>();
            var contact = body.AddComponent<CharacterHandContact>();
            var seat = Track(new GameObject("Seat")).AddComponent<VehicleSeat>();
            Assert.That(contact.TakesRightHand, Is.False);

            rider.OnBoarded(seat);
            Assert.That(contact.TakesRightHand, Is.False);
            seat.SetHandGrips(Track(new GameObject("Wheel")).transform, null);
            Assert.That(contact.TakesRightHand, Is.True);

            contact.Settings = Track(ScriptableObject.CreateInstance<CharacterHandContactSettings>());
            contact.Settings.UsesSeats = false;
            Assert.That(contact.TakesRightHand, Is.False);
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

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using GameKit.Runtime;
using GameKit.World;
using Shooter.Core;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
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
            Assert.That(settings.UsesLadderFeet, Is.True);
            Assert.That(settings.LadderFootSpacing, Is.EqualTo(0.25f));
            Assert.That(settings.LadderFootHeight, Is.EqualTo(0.25f));
            Assert.That(settings.Elbow, Is.EqualTo(new Vector3(0.6f, -0.8f, -0.2f)));
            Assert.That(settings.ReachesInteractables, Is.True);
            Assert.That(settings.InteractTouchSeconds, Is.EqualTo(0.4f));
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
        public void TheBodyGetsAReachWithTheTouchSecondsUnlessTheSettingsTurnItOff()
        {
            var contact = Track(new GameObject("Body")).AddComponent<CharacterHandContact>();
            var settings = Track(ScriptableObject.CreateInstance<CharacterHandContactSettings>());
            settings.InteractTouchSeconds = 0.25f;
            contact.Settings = settings;

            var reach = contact.AttachReachIfEnabled();
            Assert.That(reach, Is.Not.Null);
            Assert.That(contact.GetComponent<CharacterReach>(), Is.SameAs(reach));
            Assert.That(reach.TouchSeconds, Is.EqualTo(0.25f));

            settings.InteractTouchSeconds = 0.6f;
            Assert.That(contact.AttachReachIfEnabled(), Is.SameAs(reach), "a second call keeps the one reach");
            Assert.That(reach.TouchSeconds, Is.EqualTo(0.6f));

            var off = Track(new GameObject("Off")).AddComponent<CharacterHandContact>();
            off.Settings = Track(ScriptableObject.CreateInstance<CharacterHandContactSettings>());
            off.Settings.ReachesInteractables = false;
            Assert.That(off.AttachReachIfEnabled(), Is.Null);
            Assert.That(off.GetComponent<CharacterReach>(), Is.Null);
        }

        [Test]
        public void ATouchTimeOutOfRangeKeepsTheReachsOwn()
        {
            var contact = Track(new GameObject("Body")).AddComponent<CharacterHandContact>();
            contact.Settings = Track(ScriptableObject.CreateInstance<CharacterHandContactSettings>());
            contact.Settings.InteractTouchSeconds = float.NaN;
            LogAssert.Expect(LogType.Warning, new Regex("^" + Regex.Escape(CharacterHandContact.LogTag)));

            var reach = contact.AttachReachIfEnabled();

            Assert.That(reach.TouchSeconds, Is.EqualTo(CharacterReach.DefaultTouchSeconds));
        }

        // はしご・縁・握る点で左手を合わせている分だけ武器が譲るので、二つが同じ左腕を引き合わない。
        [TestCase(1f, 0f, 1f)]
        [TestCase(1f, 0.25f, 0.75f)]
        [TestCase(1f, 1f, 0f)]
        [TestCase(0.5f, 0.5f, 0.25f)]
        [TestCase(0f, 0.5f, 0f)]
        public void TheWeaponYieldsTheLeftArmByWhatTheContactTakes(float hold, float contact, float expected)
        {
            var weapon = CharacterWeaponHold.LeftArmWeight(hold, contact);

            Assert.That(weapon, Is.EqualTo(expected).Within(1e-5f));
            Assert.That(weapon + contact, Is.LessThanOrEqualTo(1f + 1e-5f));
        }

        [Test]
        public void AReachDoesNotTakeTheLeftHandWhileTheWeaponHoldsItAndAReloadKeepsItArmed()
        {
            var body = Track(new GameObject("Body"));
            var contact = body.AddComponent<CharacterHandContact>();
            contact.Settings = Track(ScriptableObject.CreateInstance<CharacterHandContactSettings>());
            var reach = contact.AttachReachIfEnabled();
            var leftHeld = true;
            reach.ArmedOverride = right => right || leftHeld;
            var lever = Track(new GameObject("Lever")).AddComponent<HandGripPoint>();
            lever.transform.position = new Vector3(-0.5f, 1f, 0.5f);

            Assert.That(reach.Touch(lever), Is.False, "a rifle in both hands, reloading or not, leaves no hand for the lever");
            Assert.That(contact.TryGetGrip(false, out _, out _, out _), Is.False, "so the contact gives the weapon nothing to yield");

            leftHeld = false;
            Assert.That(reach.Touch(lever), Is.True);
            Assert.That(contact.TryGetGrip(false, out _, out _, out _), Is.True);
            Assert.That(contact.TryGetGrip(true, out _, out _, out _), Is.False, "the hand on the gun stays on it");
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

        [TestCase(0.4f, 0.8f, 0.4f)]
        [TestCase(0.8f, 0.8f, 1.2f)]
        [TestCase(1.2f, 1.6f, 1.2f)]
        public void OnALadderTheFeetTakeEveryOtherRungInTurn(float feet, float left, float right)
        {
            var span = new LadderSpan(System.Numerics.Vector3.Zero, System.Numerics.Vector3.UnitZ, 3f, 0.8f);

            Assert.That(TraversalHandGrips.TryLadderFoot(span, 0.4f, feet, 0.25f, 0.25f, false, out var leftRest), Is.True);
            Assert.That(TraversalHandGrips.TryLadderFoot(span, 0.4f, feet, 0.25f, 0.25f, true, out var rightRest), Is.True);

            Assert.That(leftRest.position.y, Is.EqualTo(left).Within(1e-4f));
            Assert.That(rightRest.position.y, Is.EqualTo(right).Within(1e-4f));
            Assert.That(rightRest.position.x, Is.EqualTo(0.125f).Within(1e-4f));
            Assert.That(leftRest.position.x, Is.EqualTo(-0.125f).Within(1e-4f));
            Assert.That(rightRest.position.z, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(Vector3.Angle(rightRest.forward, Vector3.forward), Is.LessThan(0.1f), "the toes point into the ladder");
            Assert.That(Vector3.Angle(rightRest.up, Vector3.up), Is.LessThan(0.1f));
        }

        [Test]
        public void TheFeetLeaveTheRungsTheyCannotStandOn()
        {
            var span = new LadderSpan(System.Numerics.Vector3.Zero, System.Numerics.Vector3.UnitZ, 3f, 0.8f);

            Assert.That(TraversalHandGrips.TryLadderFoot(span, 0f, 1f, 0.25f, 0.25f, true, out _), Is.False, "a ladder without rungs");
            Assert.That(TraversalHandGrips.TryLadderFoot(span, 0.4f, 0f, 0.25f, 0.25f, false, out _), Is.False, "the ground is not a rung");
            Assert.That(TraversalHandGrips.TryLadderFoot(span, 0.4f, 0f, 0.25f, 0.25f, true, out var first), Is.True);
            Assert.That(first.position.y, Is.EqualTo(0.4f).Within(1e-4f));

            Assert.That(TraversalHandGrips.TryLadderFoot(span, 0.4f, 2.5f, 0.25f, 0.25f, false, out var high), Is.True);
            Assert.That(high.position.y, Is.EqualTo(2.4f).Within(1e-4f));
            Assert.That(TraversalHandGrips.TryLadderFoot(span, 0.4f, 2.6f, 0.25f, 0.25f, false, out _), Is.False, "the top rung of its side is too far below");
            Assert.That(TraversalHandGrips.TryLadderFoot(span, 0.4f, 2.6f, 0.25f, 0.25f, true, out var top), Is.True);
            Assert.That(top.position.y, Is.EqualTo(2.8f).Within(1e-4f));

            Assert.That(TraversalHandGrips.TryLadderFoot(span, 0.4f, 1f, 0.25f, 2f, true, out var wide), Is.True);
            Assert.That(wide.position.x, Is.EqualTo(0.4f).Within(1e-4f), "the feet stay within the ladder");
        }

        [Test]
        public void FootSourcesComeBeforeTheSeatInTheOrderTheyWereAdded()
        {
            var body = Track(new GameObject("Body"));
            var rider = body.AddComponent<VehicleTestRider>();
            var contact = body.AddComponent<CharacterHandContact>();
            contact.Settings = Track(ScriptableObject.CreateInstance<CharacterHandContactSettings>());
            Assert.That(contact.TryGetFootRest(true, out _, out _), Is.False);

            var seat = Track(new GameObject("Seat")).AddComponent<VehicleSeat>();
            var pedal = Track(new GameObject("Pedal")).transform;
            pedal.position = new Vector3(0.1f, 0.3f, 0.4f);
            seat.SetFootRests(pedal, null);
            rider.OnBoarded(seat);
            Assert.That(contact.TryGetFootRest(true, out var onSeat, out var seatSpace), Is.True);
            Assert.That(onSeat.position, Is.EqualTo(pedal.position));
            Assert.That(seatSpace, Is.SameAs(pedal));

            var none = new FootSource(null, null);
            var board = Track(new GameObject("Board")).transform;
            var first = new FootSource(new Pose(Vector3.one, Quaternion.identity), board);
            var second = new FootSource(new Pose(Vector3.up, Quaternion.identity), null);
            contact.AddFootSource(none);
            contact.AddFootSource(first);
            contact.AddFootSource(second);
            Assert.That(contact.TryGetFootRest(true, out var fromSource, out var sourceSpace), Is.True);
            Assert.That(fromSource.position, Is.EqualTo(Vector3.one));
            Assert.That(sourceSpace, Is.SameAs(board));

            contact.RemoveFootSource(first);
            Assert.That(contact.TryGetFootRest(true, out var next, out var nextSpace), Is.True);
            Assert.That(next.position, Is.EqualTo(Vector3.up));
            Assert.That(nextSpace, Is.Null);

            contact.RemoveFootSource(second);
            Assert.That(contact.TryGetFootRest(true, out var back, out _), Is.True);
            Assert.That(back.position, Is.EqualTo(pedal.position), "without a source the seat is used again");
            contact.Settings.UsesSeats = false;
            Assert.That(contact.TryGetFootRest(true, out _, out _), Is.False);
            Assert.Throws<ArgumentNullException>(() => contact.AddFootSource(null));
        }

        [Test]
        public void AHandSourceCanHandOverTheThingItMovesWithAndTheFingerCurl()
        {
            var contact = Track(new GameObject("Body")).AddComponent<CharacterHandContact>();
            contact.Settings = Track(ScriptableObject.CreateInstance<CharacterHandContactSettings>());
            var grip = new HandGrip(Vector3.one, Vector3.forward, Vector3.up);
            var plain = new GripOnlySource(grip);
            contact.AddSource(plain);

            Assert.That(contact.TryGetGrip(true, out var found, out var space, out var curl), Is.True);
            Assert.That(found.Position, Is.EqualTo(grip.Position));
            Assert.That(space, Is.Null, "a source that only gives the grip moves with nothing");
            Assert.That(curl, Is.Null, "and curls the fingers by the arm settings");

            var handle = Track(new GameObject("Handle")).transform;
            contact.RemoveSource(plain);
            contact.AddSource(new MovingGripSource(grip, handle, 0f));
            Assert.That(contact.TryGetGrip(true, out _, out space, out curl), Is.True);
            Assert.That(space, Is.SameAs(handle));
            Assert.That(curl, Is.EqualTo(0f));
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

        private sealed class FootSource : ICharacterFootSource
        {
            private readonly Pose? _rest;
            private readonly Transform _space;

            public FootSource(Pose? rest, Transform space)
            {
                _rest = rest;
                _space = space;
            }

            public bool TryGetFootRest(bool right, out Pose rest, out Transform space)
            {
                rest = _rest ?? default;
                space = _space;
                return _rest.HasValue;
            }
        }

        private sealed class GripOnlySource : ICharacterHandSource
        {
            private readonly HandGrip _grip;

            public GripOnlySource(HandGrip grip)
            {
                _grip = grip;
            }

            public bool TryGetGrip(bool right, out HandGrip grip)
            {
                grip = _grip;
                return true;
            }
        }

        private sealed class MovingGripSource : ICharacterHandSource
        {
            private readonly HandGrip _grip;
            private readonly Transform _space;
            private readonly float? _curl;

            public MovingGripSource(HandGrip grip, Transform space, float? curl)
            {
                _grip = grip;
                _space = space;
                _curl = curl;
            }

            public bool TryGetGrip(bool right, out HandGrip grip)
            {
                grip = _grip;
                return true;
            }

            public bool TryGetGrip(bool right, out HandGrip grip, out Transform space, out float? fingerCurlDegrees)
            {
                grip = _grip;
                space = _space;
                fingerCurlDegrees = _curl;
                return true;
            }
        }
    }
}

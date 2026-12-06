using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // Edit Mode では Animator が骨を書かないので、T ポーズで組んだ骨をアニメーションの評価の結果とみなす。
    public sealed class HumanRigTests
    {
        private const float Tolerance = 1e-3f;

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

        [TestCase(true)]
        [TestCase(false)]
        public void ReachPutsThePalmOnTheGripAndTurnsTheHandToIt(bool right)
        {
            var arm = HumanArm.Bind(CreateHuman(), right);
            var side = right ? 1f : -1f;
            var grip = new HandGrip(new Vector3(side * 0.2f, 1.3f, 0.35f), Vector3.forward, Vector3.up);

            arm.Reach(grip, arm.Upper.position + new Vector3(side * 0.7f, -0.7f, -0.2f), 1f);

            AssertNear(arm.Hand.position + (arm.Hand.rotation * arm.PalmLocal), grip.Position);
            Assert.That(Quaternion.Angle(arm.Hand.rotation, arm.HandRotation(grip)), Is.LessThan(0.1f));
            Assert.That(arm.Lower.position.y, Is.LessThan(arm.Upper.position.y), "the elbow bends toward the pole");
        }

        [Test]
        public void ReachingAgainFromTheSolvedPoseGivesTheSamePose()
        {
            var arm = HumanArm.Bind(CreateHuman(), true);
            var grip = new HandGrip(new Vector3(0.2f, 1.3f, 0.35f), Vector3.forward, Vector3.up);
            var pole = arm.Upper.position + Vector3.down;
            arm.Reach(grip, pole, 1f);
            var upper = arm.Upper.rotation;
            var lower = arm.Lower.rotation;

            arm.Reach(grip, pole, 1f);

            Assert.That(Quaternion.Angle(arm.Upper.rotation, upper), Is.LessThan(0.1f));
            Assert.That(Quaternion.Angle(arm.Lower.rotation, lower), Is.LessThan(0.1f), "the forearm twist does not pile up");
        }

        [TestCase(1)]
        [TestCase(3)]
        public void RestoreGivesBackThePoseBeforeTheFirstReach(int reaches)
        {
            var animator = CreateHuman();
            var arm = HumanArm.Bind(animator, true);
            var finger = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            arm.Upper.localRotation = Quaternion.Euler(0f, 0f, -30f);
            finger.localRotation = Quaternion.Euler(0f, 0f, -20f);
            var bones = new[] { arm.Upper, arm.Lower, arm.Hand, finger };
            var before = Array.ConvertAll(bones, b => b.localRotation);
            for (var i = 0; i < reaches; i++)
            {
                arm.Reach(new HandGrip(new Vector3(0.2f, 1.3f, 0.35f), Vector3.forward, Vector3.up), arm.Upper.position + Vector3.down, 0.5f);
            }

            Assert.That(Quaternion.Angle(arm.Upper.localRotation, before[0]), Is.GreaterThan(1f));
            arm.Restore();

            for (var i = 0; i < bones.Length; i++)
            {
                Assert.That(Quaternion.Angle(bones[i].localRotation, before[i]), Is.LessThan(0.1f), bones[i].name);
            }
        }

        [Test]
        public void ReachingPartWayEveryFrameDoesNotPileUpWhenRestored()
        {
            var arm = HumanArm.Bind(CreateHuman(), true);
            var grip = new HandGrip(new Vector3(0.2f, 1.3f, 0.35f), Vector3.forward, Vector3.up);
            var pole = arm.Upper.position + Vector3.down;
            arm.Reach(grip, pole, 0.5f);
            var upper = arm.Upper.localRotation;
            var hand = arm.Hand.rotation;
            for (var i = 0; i < 5; i++)
            {
                arm.Restore();
                arm.Reach(grip, pole, 0.5f);
            }

            Assert.That(Quaternion.Angle(arm.Upper.localRotation, upper), Is.LessThan(0.1f));
            Assert.That(Quaternion.Angle(arm.Hand.rotation, hand), Is.LessThan(0.1f));
        }

        [Test]
        public void RestoreKeepsABoneWrittenAfterTheReachAndHappensOnce()
        {
            var arm = HumanArm.Bind(CreateHuman(), true);
            var lower = arm.Lower.localRotation;
            arm.Reach(new HandGrip(new Vector3(0.2f, 1.3f, 0.35f), Vector3.forward, Vector3.up), arm.Upper.position + Vector3.down, 1f);
            var reached = arm.Lower.localRotation;
            var written = Quaternion.Euler(0f, 0f, 80f);
            arm.Upper.localRotation = written;

            arm.Restore();
            Assert.That(Quaternion.Angle(arm.Upper.localRotation, written), Is.LessThan(0.1f));
            Assert.That(Quaternion.Angle(arm.Lower.localRotation, lower), Is.LessThan(0.1f));

            arm.Lower.localRotation = reached;
            arm.Restore();
            Assert.That(Quaternion.Angle(arm.Lower.localRotation, reached), Is.LessThan(0.1f));
        }

        [Test]
        public void AtWeightZeroTheArmKeepsItsPose()
        {
            var arm = HumanArm.Bind(CreateHuman(), true);
            var upper = arm.Upper.rotation;
            var hand = arm.Hand.rotation;

            arm.Reach(new HandGrip(new Vector3(0.2f, 1.3f, 0.35f), Vector3.forward, Vector3.up), Vector3.zero, 0f);

            Assert.That(arm.Upper.rotation, Is.EqualTo(upper));
            Assert.That(arm.Hand.rotation, Is.EqualTo(hand));
            Assert.Throws<ArgumentOutOfRangeException>(() => arm.Reach(default, Vector3.zero, 1.5f));
        }

        [Test]
        public void TheLengthsComeFromTheBonesAndTheSpec()
        {
            var arm = HumanArm.Bind(CreateHuman(), true, new HumanArmSpec(palmMeters: 0.1f, maxReach: 0.5f));

            Assert.That(arm.Length, Is.EqualTo(0.55f).Within(Tolerance));
            Assert.That(arm.MaxReach, Is.EqualTo(0.275f).Within(Tolerance));
            Assert.That(arm.PalmLocal.magnitude, Is.EqualTo(0.1f).Within(Tolerance));
        }

        [Test]
        public void ARigThatIsNotHumanHasNoArmAndNoTorso()
        {
            var animator = Track(new GameObject("Generic")).AddComponent<Animator>();

            Assert.That(HumanArm.Bind(animator, true), Is.Null);
            Assert.That(HumanArm.Bind(null, true), Is.Null);
            Assert.That(HumanTorso.AboveLegs(animator), Is.Empty);
        }

        [Test]
        public void TheTorsoLeavesOutBonesTheLegsHangFrom()
        {
            var normal = CreateHuman();
            var biped = CreateHuman(legsUnderSpine: true);

            Assert.That(
                HumanTorso.AboveLegs(normal),
                Is.EqualTo(new[] { normal.GetBoneTransform(HumanBodyBones.Spine), normal.GetBoneTransform(HumanBodyBones.Chest) }));
            Assert.That(HumanTorso.AboveLegs(biped), Is.EqualTo(new[] { biped.GetBoneTransform(HumanBodyBones.Chest) }));
        }

        [Test]
        public void CurlStartsFromTheOpenFingersEachTime()
        {
            var animator = CreateHuman();
            var arm = HumanArm.Bind(animator, true);
            var finger = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            var open = finger.localRotation;

            arm.Curl(40f);
            arm.Curl(40f);

            Assert.That(Quaternion.Angle(finger.localRotation, open), Is.EqualTo(40f).Within(0.1f));
        }

        [Test]
        public void TurnsAreUndoneEvenWhenABoneIsTurnedTwice()
        {
            var bone = Track(new GameObject("Bone")).transform;
            var turns = new BoneTurns();
            turns.Turn(null, Quaternion.identity);
            turns.Turn(bone, Quaternion.Euler(20f, 0f, 0f));
            turns.Turn(bone, Quaternion.Euler(0f, 30f, 0f));

            turns.Restore();

            Assert.That(Quaternion.Angle(bone.localRotation, Quaternion.identity), Is.LessThan(0.1f));
        }

        [Test]
        public void ABoneWrittenAfterTheTurnKeepsWhatWasWritten()
        {
            var bone = Track(new GameObject("Bone")).transform;
            var turns = new BoneTurns();
            turns.Turn(bone, Quaternion.Euler(20f, 0f, 0f));
            var written = Quaternion.Euler(0f, 50f, 0f);
            bone.localRotation = written;

            turns.Restore();

            Assert.That(Quaternion.Angle(bone.localRotation, written), Is.LessThan(0.1f));
        }

        [Test]
        public void SlidingBackBringsTheWristIntoReach()
        {
            Assert.That(HumanArm.SlideIntoReach(new Vector3(0.3f, 0f, 0.9f), Vector3.forward, 0.5f), Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(HumanArm.SlideIntoReach(new Vector3(0.3f, 0f, 0.4f), Vector3.forward, 0.5f), Is.EqualTo(0f).Within(1e-5f));
            Assert.That(HumanArm.SlideIntoReach(new Vector3(0.6f, 0f, 0.4f), Vector3.forward, 0.5f), Is.EqualTo(0.4f).Within(1e-5f), "out of reach to the side, it comes level with the shoulder");
        }

        [Test]
        public void TheSettingsStartFromTheSpecDefaultsAndReportInvalidValues()
        {
            var settings = Track(ScriptableObject.CreateInstance<HumanArmSettings>());
            var spec = settings.ToSpec();
            Assert.That(spec.PalmMeters, Is.EqualTo(HumanArmSpec.DefaultPalmMeters));
            Assert.That(spec.StartFlexDegrees, Is.EqualTo(HumanArmSpec.DefaultStartFlexDegrees));
            Assert.That(spec.ForearmTwist, Is.EqualTo(HumanArmSpec.DefaultForearmTwist));
            Assert.That(spec.FingerCurlDegrees, Is.EqualTo(HumanArmSpec.DefaultFingerCurlDegrees));
            Assert.That(spec.MaxReach, Is.EqualTo(HumanArmSpec.DefaultMaxReach));

            settings.ForearmTwist = 2f;
            Assert.Throws<InvalidOperationException>(() => settings.ToSpec());
        }

        [Test]
        public void LookingTurnsTheHeadByTheAngleToThePointAndRestoreGivesItBack()
        {
            var animator = CreateHuman();
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            var spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            var look = HumanLook.Bind(animator, new HumanLookSpec(blendSeconds: 0f));
            var direction = new Vector3(1f, 0.5f, 1.5f);

            look.Apply(animator.transform, head.position + direction, 1f, 0.1f);

            Assert.That(Vector3.Angle(head.forward, direction), Is.LessThan(0.1f));
            Assert.That(Quaternion.Angle(spine.rotation, Quaternion.identity), Is.GreaterThan(0.1f), "the torso takes its share");
            look.Restore();
            Assert.That(Quaternion.Angle(head.localRotation, Quaternion.identity), Is.LessThan(0.1f));
            Assert.That(Quaternion.Angle(spine.localRotation, Quaternion.identity), Is.LessThan(0.1f));
        }

        [Test]
        public void LookingEveryFrameDoesNotPileUpAndNoPointReturnsToTheFront()
        {
            var animator = CreateHuman();
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            var look = HumanLook.Bind(animator, new HumanLookSpec(blendSeconds: 0f));
            for (var i = 0; i < 5; i++)
            {
                look.Apply(animator.transform, new Vector3(2f, 1.6f, 2f), 1f, 0.1f);
            }

            Assert.That(Vector3.Angle(head.forward, new Vector3(1f, 0f, 1f)), Is.LessThan(0.5f));
            look.Apply(animator.transform, null, 1f, 0.1f);
            Assert.That(Quaternion.Angle(head.rotation, Quaternion.identity), Is.LessThan(0.1f));
            look.Apply(animator.transform, new Vector3(0f, 1.6f, -5f), 1f, 0.1f);
            Assert.That(Quaternion.Angle(head.rotation, Quaternion.identity), Is.LessThan(0.1f), "a point behind is given up");
        }

        [Test]
        public void TurnsAndArmsLaidOverALookAreUndoneBeforeIt()
        {
            var animator = CreateHuman();
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            var look = HumanLook.Bind(animator, new HumanLookSpec(blendSeconds: 0f));
            var arm = HumanArm.Bind(animator, true);
            var over = new BoneTurns();
            var upper = arm.Upper.localRotation;
            for (var i = 0; i < 3; i++)
            {
                arm.Restore();
                over.Restore();
                look.Apply(animator.transform, new Vector3(2f, 1.6f, 2f), 1f, 0.1f);
                over.Turn(head, Quaternion.Euler(20f, 0f, 0f));
                arm.Reach(new HandGrip(new Vector3(0.2f, 1.3f, 0.35f), Vector3.forward, Vector3.up), arm.Upper.position + Vector3.down, 0.5f);
            }

            arm.Restore();
            over.Restore();
            look.Restore();

            Assert.That(Quaternion.Angle(head.localRotation, Quaternion.identity), Is.LessThan(0.1f));
            Assert.That(Quaternion.Angle(arm.Upper.localRotation, upper), Is.LessThan(0.1f));
        }

        [Test]
        public void ARigThatIsNotHumanDoesNotLook()
        {
            Assert.That(HumanLook.Bind(null), Is.Null);
            Assert.That(HumanLook.Bind(Track(new GameObject("Generic")).AddComponent<Animator>()), Is.Null);
        }

        [Test]
        public void TheLookSettingsStartFromTheSpecDefaultsAndReportInvalidValues()
        {
            var settings = Track(ScriptableObject.CreateInstance<HumanLookSettings>());
            var spec = settings.ToSpec();
            Assert.That(spec.MaxYawDegrees, Is.EqualTo(HumanLookSpec.DefaultMaxYawDegrees));
            Assert.That(spec.MaxPitchUpDegrees, Is.EqualTo(HumanLookSpec.DefaultMaxPitchUpDegrees));
            Assert.That(spec.MaxPitchDownDegrees, Is.EqualTo(HumanLookSpec.DefaultMaxPitchDownDegrees));
            Assert.That(spec.GiveUpYawDegrees, Is.EqualTo(HumanLookSpec.DefaultGiveUpYawDegrees));
            Assert.That(spec.RegainMarginDegrees, Is.EqualTo(HumanLookSpec.DefaultRegainMarginDegrees));
            Assert.That(spec.Sharpness, Is.EqualTo(HumanLookSpec.DefaultSharpness));
            Assert.That(spec.BlendSeconds, Is.EqualTo(HumanLookSpec.DefaultBlendSeconds));
            Assert.That(spec.TorsoShare, Is.EqualTo(HumanLookSpec.DefaultTorsoShare));
            Assert.That(spec.NeckShare, Is.EqualTo(HumanLookSpec.DefaultNeckShare));
            Assert.That(spec.MaxCameraDistance, Is.EqualTo(HumanLookSpec.DefaultMaxCameraDistance));

            settings.Sharpness = 0f;
            Assert.Throws<InvalidOperationException>(() => settings.ToSpec());
        }

        [Test]
        public void AContactPutsThePalmOnTheGripAndLetsGoWithoutPilingUp()
        {
            var arm = HumanArm.Bind(CreateHuman(), true);
            var upper = arm.Upper.localRotation;
            var contact = new HandContact(arm, new HandContactSpec(blendSeconds: 0.2f));
            var grip = new HandGrip(new Vector3(0.2f, 1.3f, 0.35f), Vector3.forward, Vector3.up);

            contact.Apply(grip, Vector3.down, 1f, 0.1f);
            Assert.That(contact.Weight, Is.EqualTo(0.5f).Within(1e-5f));
            contact.Apply(grip, Vector3.down, 1f, 0.1f);
            AssertNear(arm.Hand.position + (arm.Hand.rotation * arm.PalmLocal), grip.Position);

            contact.Apply(null, Vector3.down, 1f, 0.1f);
            Assert.That(contact.Weight, Is.EqualTo(0.5f).Within(1e-5f));
            contact.Apply(null, Vector3.down, 1f, 0.1f);
            Assert.That(contact.Weight, Is.EqualTo(0f));
            Assert.That(Quaternion.Angle(arm.Upper.localRotation, upper), Is.LessThan(0.1f));
        }

        [Test]
        public void AContactMovesTowardANewGripAndIgnoresOneOutOfReach()
        {
            var arm = HumanArm.Bind(CreateHuman(), true);
            var contact = new HandContact(arm, new HandContactSpec(blendSeconds: 0f, moveSharpness: 10f));
            var first = new HandGrip(new Vector3(0.2f, 1.3f, 0.35f), Vector3.forward, Vector3.up);
            var second = new HandGrip(new Vector3(0.2f, 1.5f, 0.35f), Vector3.forward, Vector3.up);
            contact.Apply(first, Vector3.down, 1f, 0.1f);

            contact.Apply(second, Vector3.down, 1f, 0.1f);

            var blend = 1f - Mathf.Exp(-1f);
            AssertNear(arm.Hand.position + (arm.Hand.rotation * arm.PalmLocal), Vector3.Lerp(first.Position, second.Position, blend));
            contact.Apply(new HandGrip(new Vector3(0f, 1.4f, 5f), Vector3.forward, Vector3.up), Vector3.down, 1f, 0.1f);
            Assert.That(contact.Weight, Is.EqualTo(0f));
            Assert.Throws<ArgumentNullException>(() => new HandContact(null));
        }

        [Test]
        public void TheContactSettingsStartFromTheSpecDefaultsAndReportInvalidValues()
        {
            var settings = Track(ScriptableObject.CreateInstance<HandContactSettings>());
            var spec = settings.ToSpec();
            Assert.That(spec.BlendSeconds, Is.EqualTo(0.15f));
            Assert.That(spec.MoveSharpness, Is.EqualTo(18f));
            Assert.That(spec.OverreachMeters, Is.EqualTo(0.1f));
            Assert.That(spec.MaxCameraDistance, Is.EqualTo(30f));
            Assert.That(spec.SolvesAt(30f), Is.True);
            Assert.That(spec.SolvesAt(30.1f), Is.False);

            settings.MoveSharpness = 0f;
            Assert.Throws<InvalidOperationException>(() => settings.ToSpec());
        }

        [Test]
        public void AContactOnAMovingThingDoesNotTrailBehindIt()
        {
            var animator = CreateHuman();
            var arm = HumanArm.Bind(animator, true);
            var contact = new HandContact(arm, new HandContactSpec(blendSeconds: 1f, moveSharpness: 1f));
            var wheel = Track(new GameObject("Wheel")).transform;
            wheel.position = new Vector3(0.2f, 1.3f, 0.35f);
            contact.Apply(new HandGrip(wheel.position, wheel.forward, wheel.up), wheel, Vector3.down, 1f, 1f);

            animator.transform.position += Vector3.forward * 5f;
            wheel.position += Vector3.forward * 5f;
            contact.Apply(new HandGrip(wheel.position, wheel.forward, wheel.up), wheel, Vector3.down, 1f, 0.1f);

            AssertNear(arm.Hand.position + (arm.Hand.rotation * arm.PalmLocal), wheel.position);
            Object.DestroyImmediate(wheel.gameObject);
            contact.Apply(null, Vector3.down, 1f, 0.1f);
            Assert.That(contact.Weight, Is.EqualTo(0f), "a thing that is gone lets the hand go at once");
        }

        [Test]
        public void AContactCanLayTheFingersFlat()
        {
            var animator = CreateHuman();
            var finger = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            var open = finger.localRotation;
            var contact = new HandContact(HumanArm.Bind(animator, true), new HandContactSpec(blendSeconds: 0f));
            var grip = new HandGrip(new Vector3(0.2f, 1.3f, 0.35f), Vector3.up, Vector3.left);

            contact.Apply(grip, null, Vector3.down, 0f, 1f, 0.1f);
            Assert.That(Quaternion.Angle(finger.localRotation, open), Is.LessThan(0.1f));
            contact.Apply(grip, null, Vector3.down, null, 1f, 0.1f);
            Assert.That(Quaternion.Angle(finger.localRotation, open), Is.EqualTo(40f).Within(0.1f));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AFootIsPutOnItsRestAndGivenBack(bool right)
        {
            var animator = CreateHuman();
            var upper = animator.GetBoneTransform(right ? HumanBodyBones.RightUpperLeg : HumanBodyBones.LeftUpperLeg);
            var before = upper.localRotation;
            var contact = FootContact.Bind(animator, right, new HandContactSpec(blendSeconds: 0f));
            var rest = Track(new GameObject("Rest")).transform;
            rest.SetPositionAndRotation(new Vector3(right ? 0.1f : -0.1f, 0.4f, 0.35f), Quaternion.Euler(-20f, 0f, 0f));
            for (var i = 0; i < 3; i++)
            {
                contact.Apply(rest, 0.1f, Vector3.forward, 1f, 0.1f);
            }

            AssertNear(contact.Foot.position, rest.position + (rest.up * 0.1f));
            Assert.That(Quaternion.Angle(contact.Foot.rotation, rest.rotation), Is.LessThan(0.1f));
            contact.Apply(null, 0.1f, Vector3.forward, 1f, 0.1f);
            Assert.That(contact.Weight, Is.EqualTo(0f));
            Assert.That(Quaternion.Angle(upper.localRotation, before), Is.LessThan(0.1f));
            rest.position = new Vector3(0f, 0f, 5f);
            contact.Apply(rest, 0.1f, Vector3.forward, 1f, 0.1f);
            Assert.That(contact.Weight, Is.EqualTo(0f), "a rest out of reach is left alone");
        }

        [Test]
        public void AFootOnAMovingThingDoesNotTrailBehindIt()
        {
            var animator = CreateHuman();
            var contact = FootContact.Bind(animator, true, new HandContactSpec(blendSeconds: 1f, moveSharpness: 1f));
            var pedal = Track(new GameObject("Pedal")).transform;
            pedal.position = new Vector3(0.1f, 0.4f, 0.35f);
            contact.Apply(new Pose(pedal.position, pedal.rotation), pedal, 0.1f, Vector3.forward, 1f, 1f);

            animator.transform.position += Vector3.forward * 5f;
            pedal.position += Vector3.forward * 5f;
            contact.Apply(new Pose(pedal.position, pedal.rotation), pedal, 0.1f, Vector3.forward, 1f, 0.1f);

            AssertNear(contact.Foot.position, pedal.position + (Vector3.up * 0.1f));
            Object.DestroyImmediate(pedal.gameObject);
            Assert.DoesNotThrow(() => contact.Apply(null, null, 0.1f, Vector3.forward, 1f, 0.1f));
            Assert.That(contact.Weight, Is.EqualTo(0.9f).Within(1e-5f), "a thing that is gone does not drop the foot at once");
        }

        [Test]
        public void AFootSlidesToANewRestInsteadOfJumping()
        {
            var animator = CreateHuman();
            var contact = FootContact.Bind(animator, true, new HandContactSpec(blendSeconds: 0f, moveSharpness: 10f));
            var first = new Vector3(0.1f, 0.4f, 0.35f);
            var second = new Vector3(0.1f, 0.5f, 0.35f);
            contact.Apply(new Pose(first, Quaternion.identity), null, 0.1f, Vector3.forward, 1f, 0.1f);
            AssertNear(contact.Foot.position, first + (Vector3.up * 0.1f));

            contact.Apply(new Pose(second, Quaternion.identity), null, 0.1f, Vector3.forward, 1f, 0.1f);

            var blend = 1f - Mathf.Exp(-1f);
            AssertNear(contact.Foot.position, Vector3.Lerp(first, second, blend) + (Vector3.up * 0.1f));
            contact.Apply(new Pose(new Vector3(0f, 0f, 5f), Quaternion.identity), null, 0.1f, Vector3.forward, 1f, 0.1f);
            Assert.That(contact.Weight, Is.EqualTo(0f), "a rest out of reach is left alone");
        }

        [Test]
        public void ARigThatIsNotHumanHasNoFootContact()
        {
            Assert.That(FootContact.Bind(null, true), Is.Null);
            Assert.That(FootContact.Bind(Track(new GameObject("Generic")).AddComponent<Animator>(), true), Is.Null);
        }

        [Test]
        public void ARecoilLeansTheBodyTheWayItIsPushedAndGivesItBack()
        {
            var animator = CreateHuman();
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            var recoil = HumanRecoil.Bind(animator, new HumanRecoilSpec(sharpness: 10f));
            recoil.Push(animator.transform, Vector3.back, 10f, 4f);

            recoil.Apply(animator.transform, 1f, 0.1f);

            Assert.That(Quaternion.Angle(head.rotation, Quaternion.identity), Is.EqualTo(14f).Within(0.1f));
            Assert.That(head.up.z, Is.LessThan(0f), "the top of the body goes the way it is pushed");
            recoil.Restore();
            Assert.That(Quaternion.Angle(head.rotation, Quaternion.identity), Is.LessThan(0.1f));
            recoil.Apply(animator.transform, 0f, 0f);
            Assert.That(Quaternion.Angle(head.rotation, Quaternion.identity), Is.LessThan(0.1f));
        }

        [Test]
        public void ALookLaidOverARecoilIsUndoneBeforeIt()
        {
            var animator = CreateHuman();
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            var recoil = HumanRecoil.Bind(animator);
            var look = HumanLook.Bind(animator, new HumanLookSpec(blendSeconds: 0f));
            recoil.Push(animator.transform, Vector3.back, 10f, 4f);
            for (var i = 0; i < 3; i++)
            {
                look.Restore();
                recoil.Apply(animator.transform, 1f, 0.02f);
                look.Apply(animator.transform, new Vector3(2f, 1.6f, 2f), 1f, 0.02f);
            }

            look.Restore();
            recoil.Restore();

            Assert.That(Quaternion.Angle(head.rotation, Quaternion.identity), Is.LessThan(0.1f));
        }

        [Test]
        public void ARigThatIsNotHumanHasNoRecoilAndTheSettingsStartFromTheSpec()
        {
            Assert.That(HumanRecoil.Bind(null), Is.Null);
            Assert.That(HumanRecoil.Bind(Track(new GameObject("Generic")).AddComponent<Animator>()), Is.Null);

            var settings = Track(ScriptableObject.CreateInstance<HumanRecoilSettings>());
            var spec = settings.ToSpec();
            Assert.That(spec.Sharpness, Is.EqualTo(HumanRecoilSpec.DefaultSharpness));
            Assert.That(spec.MaxDegrees, Is.EqualTo(HumanRecoilSpec.DefaultMaxDegrees));
            Assert.That(spec.MaxCameraDistance, Is.EqualTo(HumanRecoilSpec.DefaultMaxCameraDistance));
            settings.Sharpness = 0f;
            Assert.Throws<InvalidOperationException>(() => settings.ToSpec());
        }

        [Test]
        public void MovingTheHipsLeavesTheFeetWhereTheyStood()
        {
            var animator = CreateHuman();
            var legs = HumanLegs.Bind(animator);
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            var leftKnee = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            var hipsBefore = hips.position;
            var leftBefore = leftFoot.position;
            var rightBefore = rightFoot.position;
            var leftTurn = leftFoot.rotation;

            legs.MoveHips(new Vector3(0f, -0.1f, 0f), Vector3.forward);

            AssertNear(hips.position, hipsBefore + new Vector3(0f, -0.1f, 0f));
            AssertNear(leftFoot.position, leftBefore);
            AssertNear(rightFoot.position, rightBefore);
            Assert.That(Quaternion.Angle(leftFoot.rotation, leftTurn), Is.LessThan(0.1f));
            Assert.That(leftKnee.position.z, Is.GreaterThan(0f), "the knee bends the way it was bent");
        }

        [Test]
        public void ARigThatIsNotHumanHasNoLegs()
        {
            Assert.That(HumanLegs.Bind(null), Is.Null);
            Assert.That(HumanLegs.Bind(Track(new GameObject("Generic")).AddComponent<Animator>()), Is.Null);
        }

        private Animator CreateHuman(bool legsUnderSpine = false)
        {
            var root = Track(new GameObject("Human"));
            var human = new List<HumanBone>();
            var skeleton = new List<SkeletonBone> { Skeleton(root.transform) };

            Transform Add(string bone, string humanName, Transform parent, Vector3 worldPosition)
            {
                var added = new GameObject(bone).transform;
                added.SetParent(parent, false);
                added.position = worldPosition;
                skeleton.Add(Skeleton(added));
                var limit = new HumanLimit { useDefaultValues = true };
                human.Add(new HumanBone { boneName = bone, humanName = humanName, limit = limit });
                return added;
            }

            var hips = Add("Hips", "Hips", root.transform, new Vector3(0f, 1f, 0f));
            var spine = Add("Spine", "Spine", hips, new Vector3(0f, 1.1f, 0f));
            var chest = Add("Chest", "Chest", spine, new Vector3(0f, 1.25f, 0f));
            var neck = Add("Neck", "Neck", chest, new Vector3(0f, 1.5f, 0f));
            Add("Head", "Head", neck, new Vector3(0f, 1.6f, 0f));
            foreach (var side in new[] { "Left", "Right" })
            {
                var x = side == "Right" ? 1f : -1f;
                var thigh = Add(side + "UpperLeg", side + "UpperLeg", legsUnderSpine ? spine : hips, new Vector3(x * 0.1f, 0.95f, 0f));
                var shin = Add(side + "LowerLeg", side + "LowerLeg", thigh, new Vector3(x * 0.1f, 0.5f, 0.01f));
                Add(side + "Foot", side + "Foot", shin, new Vector3(x * 0.1f, 0.08f, 0f));
                var shoulder = Add(side + "Shoulder", side + "Shoulder", chest, new Vector3(x * 0.05f, 1.42f, 0f));
                var upper = Add(side + "UpperArm", side + "UpperArm", shoulder, new Vector3(x * 0.18f, 1.42f, 0f));
                var lower = Add(side + "LowerArm", side + "LowerArm", upper, new Vector3(x * 0.46f, 1.42f, 0f));
                var hand = Add(side + "Hand", side + "Hand", lower, new Vector3(x * 0.73f, 1.42f, 0f));
                var z = 0.03f;
                foreach (var finger in new[] { "Index", "Middle", "Little" })
                {
                    var proximal = Add(side + finger + "1", side + " " + finger + " Proximal", hand, new Vector3(x * 0.82f, 1.42f, z));
                    var middle = Add(side + finger + "2", side + " " + finger + " Intermediate", proximal, new Vector3(x * 0.86f, 1.42f, z));
                    Add(side + finger + "3", side + " " + finger + " Distal", middle, new Vector3(x * 0.89f, 1.42f, z));
                    z -= 0.03f;
                }
            }

            var description = new HumanDescription
            {
                human = human.ToArray(),
                skeleton = skeleton.ToArray(),
                upperArmTwist = 0.5f,
                lowerArmTwist = 0.5f,
                upperLegTwist = 0.5f,
                lowerLegTwist = 0.5f,
                armStretch = 0.05f,
                legStretch = 0.05f,
            };
            var avatar = Track(AvatarBuilder.BuildHumanAvatar(root, description));
            Assert.That(avatar.isValid && avatar.isHuman, Is.True, "the test body must be a valid human avatar");
            var animator = root.AddComponent<Animator>();
            animator.avatar = avatar;
            return animator;
        }

        private static SkeletonBone Skeleton(Transform bone)
        {
            return new SkeletonBone
            {
                name = bone.name,
                position = bone.localPosition,
                rotation = bone.localRotation,
                scale = Vector3.one,
            };
        }

        private static void AssertNear(Vector3 actual, Vector3 expected)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(Tolerance), $"expected {expected} but was {actual}");
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}

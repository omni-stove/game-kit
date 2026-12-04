using System;
using System.Collections.Generic;
using GameKit.Core;
using Shooter.Core;
using Shooter.Editor;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // 人型のリグで腕が届くことは GameKit.Runtime の HumanRigTests が確かめる。
    public sealed class CharacterWeaponHoldTests
    {
        private static readonly Vector3 _muzzleLocal = new Vector3(0f, 0f, 0.6f);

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
            var settings = CreateSettings();

            Assert.That(settings.AttachToCharacters, Is.False);
            Assert.That(settings.Arms, Is.Null);
            Assert.That(settings.BlendSeconds, Is.EqualTo(0.15f));
            Assert.That(settings.GripFromAnchor, Is.EqualTo(new Vector3(0f, -0.06f, -0.06f)));
            Assert.That(settings.EyeAboveHeadBone, Is.EqualTo(0.06f));
            Assert.That(settings.LoweredHeight, Is.EqualTo(-0.3f));
            Assert.That(settings.RaisedHeight, Is.EqualTo(-0.1f));
            Assert.That(settings.TorsoShare(10f), Is.EqualTo(0.5f));
            Assert.That(settings.TorsoShare(-10f), Is.EqualTo(0.3f));
            Assert.That(settings.HeadPitchShare, Is.EqualTo(0.3f));
            Assert.That(settings.PitchSharpness, Is.EqualTo(14f));
            Assert.That(settings.RightElbow, Is.EqualTo(new Vector3(0.7f, -0.7f, -0.2f)));
            Assert.That(settings.LeftElbow, Is.EqualTo(new Vector3(-0.5f, -0.8f, 0.1f)));
            Assert.That(settings.LeftElbowUnder, Is.EqualTo(new Vector3(0.35f, -0.9f, 0.1f)));
            Assert.That(settings.Muzzle, Is.EqualTo(new Vector3(0f, 0f, 0.3f)));
            Assert.That(settings.SupportFraction, Is.EqualTo(0.5f));
            Assert.That(settings.SupportDrop, Is.EqualTo(0.05f));
            Assert.That(settings.MinSupportForward, Is.EqualTo(0.1f));
            Assert.That(settings.SwayPositionShare, Is.EqualTo(0f), "the gun does not sway unless the game asks for it");
            Assert.That(settings.SwayRotationShare, Is.EqualTo(0f), "the gun does not sway unless the game asks for it");
            Assert.That(settings.SwayAimShare, Is.EqualTo(0.3f));
            Assert.That(settings.SwayMaxMeters, Is.EqualTo(0.05f));
            Assert.That(settings.SwayMaxDegrees, Is.EqualTo(8f));
            Assert.That(settings.SwaySharpness, Is.EqualTo(3f));
        }

        [Test]
        public void TheReloadHandIsOnAndTheWallRetractIsOffByDefault()
        {
            var settings = CreateSettings();

            Assert.That(settings.ReloadLeftHand, Is.True);
            Assert.That(settings.Magazine, Is.EqualTo(new Vector3(0f, -0.1f, 0.1f)));
            Assert.That(settings.ReloadHip, Is.EqualTo(new Vector3(-0.15f, -0.05f, 0.05f)));
            var reload = settings.ToReloadHandSpec();
            Assert.That(reload.MagazineAt, Is.EqualTo(ReloadHandSpec.DefaultMagazineAt));
            Assert.That(reload.HipAt, Is.EqualTo(ReloadHandSpec.DefaultHipAt));
            Assert.That(reload.MagazineReturnAt, Is.EqualTo(ReloadHandSpec.DefaultMagazineReturnAt));
            Assert.That(reload.RoundHipAt, Is.EqualTo(ReloadHandSpec.DefaultRoundHipAt));
            Assert.That(reload.RoundMagazineAt, Is.EqualTo(ReloadHandSpec.DefaultRoundMagazineAt));
            Assert.That(reload.ReturnSeconds, Is.EqualTo(ReloadHandSpec.DefaultReturnSeconds));

            Assert.That(settings.WallRetract, Is.False, "the gun is not pulled back unless the game asks for it");
            Assert.That(settings.WallMask.value, Is.EqualTo(Physics.DefaultRaycastLayers));
            Assert.That(settings.WallProbeRadius, Is.EqualTo(0.03f));
            Assert.That(settings.WallProbeBeyondMuzzle, Is.EqualTo(0.1f));
            var retract = settings.ToWeaponRetractSpec();
            Assert.That(retract.MaxRetractMeters, Is.EqualTo(WeaponRetractSpec.DefaultMaxRetractMeters));
            Assert.That(retract.MaxLowerDegrees, Is.EqualTo(WeaponRetractSpec.DefaultMaxLowerDegrees));
            Assert.That(retract.WallMarginMeters, Is.EqualTo(WeaponRetractSpec.DefaultWallMarginMeters));
            Assert.That(retract.BlendSeconds, Is.EqualTo(WeaponRetractSpec.DefaultBlendSeconds));
        }

        [Test]
        public void SettingsOutOfOrderAreRejectedWhenTurnedIntoSpecs()
        {
            var settings = CreateSettings();
            settings.ReloadHipAt = settings.ReloadMagazineAt;
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.ToReloadHandSpec());

            settings.WallMarginMeters = -1f;
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.ToWeaponRetractSpec());
        }

        [Test]
        public void TheLeftHandGoesToTheMagazineTheHipAndBackDuringAReload()
        {
            var settings = CreateSettings();
            var rifle = TestWeapons.RifleSpec();
            Assert.That(CharacterWeaponHold.MovesLeftHandForReload(settings, settings.PoseFor(rifle.Id, rifle.Category), rifle), Is.True);

            var path = new ReloadHandPath(settings.ToReloadHandSpec());
            var support = new Vector3(0.05f, 1.3f, 0.45f);
            var magazine = new Vector3(0.02f, 1.2f, 0.3f);
            var hip = new Vector3(-0.2f, 0.95f, 0.05f);
            Vector3 Hand() => CharacterWeaponHold.ReloadHandPosition(path.Weights, support, magazine, hip);

            path.Tick(0.016f, true, 0f, ReloadStyle.Whole);
            AssertNear(Hand(), support);
            path.Tick(0.016f, true, settings.ReloadMagazineAt, ReloadStyle.Whole);
            AssertNear(Hand(), magazine);
            path.Tick(0.016f, true, settings.ReloadHipAt, ReloadStyle.Whole);
            AssertNear(Hand(), hip);
            path.Tick(0.016f, true, settings.ReloadMagazineReturnAt, ReloadStyle.Whole);
            AssertNear(Hand(), magazine);
            path.Tick(0.016f, true, 1f, ReloadStyle.Whole);
            AssertNear(Hand(), support);
        }

        [Test]
        public void AnInterruptedReloadBringsTheLeftHandBackWithoutAJump()
        {
            var settings = CreateSettings();
            var path = new ReloadHandPath(settings.ToReloadHandSpec());
            var support = new Vector3(0.05f, 1.3f, 0.45f);
            var magazine = new Vector3(0.02f, 1.2f, 0.3f);
            var hip = new Vector3(-0.2f, 0.95f, 0.05f);
            path.Tick(0.016f, true, 0f, ReloadStyle.Whole);
            path.Tick(0.016f, true, settings.ReloadHipAt, ReloadStyle.Whole);
            var atHip = CharacterWeaponHold.ReloadHandPosition(path.Weights, support, magazine, hip);

            path.Tick(0.016f, false, 0f, ReloadStyle.Whole);
            var next = CharacterWeaponHold.ReloadHandPosition(path.Weights, support, magazine, hip);
            Assert.That(Vector3.Distance(next, atHip), Is.LessThan(Vector3.Distance(support, hip) * 0.5f), "the hand does not jump back to the support");

            path.Tick(settings.ReloadReturnSeconds, false, 0f, ReloadStyle.Whole);
            AssertNear(CharacterWeaponHold.ReloadHandPosition(path.Weights, support, magazine, hip), support);
        }

        [Test]
        public void AkimboMeleeAFreeLeftHandAndTheSettingOffKeepTheLeftHandAsItWas()
        {
            var settings = CreateSettings();
            var rifle = TestWeapons.RifleSpec();
            var rifleHold = settings.PoseFor(rifle.Id, rifle.Category);
            var akimbo = new WeaponSpec(TestWeapons.HandgunId, TestWeapons.HandgunNameKey, WeaponCategory.Handgun, akimbo: new AkimboSpec());
            var knife = new WeaponSpec("0f1e2d3c-4b5a-4968-8778-695a4b3c2d1e", "weapon.knife", WeaponCategory.Melee, melee: MeleeWeaponSpec.Default);

            Assert.That(CharacterWeaponHold.MovesLeftHandForReload(settings, settings.PoseFor(akimbo.Id, akimbo.Category), akimbo), Is.False);
            Assert.That(CharacterWeaponHold.MovesLeftHandForReload(settings, settings.PoseFor(knife.Id, knife.Category), knife), Is.False);
            Assert.That(CharacterWeaponHold.MovesLeftHandForReload(settings, new WeaponHoldPose { UsesLeftHand = false }, rifle), Is.False);
            Assert.That(CharacterWeaponHold.MovesLeftHandForReload(settings, rifleHold, null), Is.False);

            settings.ReloadLeftHand = false;
            Assert.That(CharacterWeaponHold.MovesLeftHandForReload(settings, rifleHold, rifle), Is.False);

            var support = new Vector3(0.05f, 1.3f, 0.45f);
            Assert.That(
                CharacterWeaponHold.ReloadHandPosition(ReloadHandWeights.Support, support, Vector3.zero, Vector3.one), Is.EqualTo(support),
                "at rest the left hand stays exactly on the support");
        }

        [Test]
        public void ThePerRoundReloadCountsTheRoundsLoadedAndTheRoundsLeft()
        {
            Assert.That(CharacterWeaponHold.ReloadRounds(5, 2, 10, false, 0), Is.EqualTo(3));
            Assert.That(CharacterWeaponHold.ReloadRounds(5, 3, 9, false, 1), Is.EqualTo(3), "a loaded round still counts");
            Assert.That(CharacterWeaponHold.ReloadRounds(5, 2, 1, false, 0), Is.EqualTo(1), "only the reserve is loaded");
            Assert.That(CharacterWeaponHold.ReloadRounds(5, 0, 0, true, 0), Is.EqualTo(5));
            Assert.That(CharacterWeaponHold.ReloadRounds(5, 5, 0, false, 0), Is.EqualTo(1), "never fewer than one round");
        }

        [Test]
        public void AGunNearAWallIsPulledBackSoItsMuzzleStopsShortOfTheWall()
        {
            var settings = CreateSettings();
            settings.WallRetract = true;
            settings.WallBlendSeconds = 0f;
            var gun = CreateGun();
            var wallFace = gun.position.z + 0.5f;
            Wall(wallFace);

            var retract = PullBack(settings, gun);

            Assert.That(retract.RetractMeters, Is.EqualTo(0.6f - (0.5f - settings.WallProbeRadius - settings.WallMarginMeters)).Within(1e-3f));
            Assert.That(retract.LowerDegrees, Is.EqualTo(0f));
            Assert.That(gun.TransformPoint(_muzzleLocal).z, Is.EqualTo(wallFace - settings.WallProbeRadius - settings.WallMarginMeters).Within(1e-3f));
            Assert.That(Quaternion.Angle(gun.rotation, Quaternion.identity), Is.LessThan(0.01f), "a short pull does not lower the gun");
        }

        [Test]
        public void AGunPulledBackAllTheWayIsLoweredAroundItsGrip()
        {
            var settings = CreateSettings();
            settings.WallRetract = true;
            settings.WallBlendSeconds = 0f;
            var gun = CreateGun();
            var start = gun.position;
            Wall(gun.position.z + 0.2f);

            var retract = PullBack(settings, gun);

            Assert.That(retract.RetractMeters, Is.EqualTo(settings.WallMaxRetractMeters).Within(1e-4f));
            Assert.That(retract.LowerDegrees, Is.GreaterThan(0f).And.LessThanOrEqualTo(settings.WallMaxLowerDegrees));
            AssertNear(gun.position, start - (Vector3.forward * settings.WallMaxRetractMeters));
            Assert.That(gun.TransformPoint(_muzzleLocal).y, Is.LessThan(start.y), "the muzzle goes down");
        }

        [Test]
        public void TheGunReturnsWhenTheWallIsGone()
        {
            var settings = CreateSettings();
            settings.WallRetract = true;
            settings.WallBlendSeconds = 0f;
            var gun = CreateGun();
            var start = gun.position;
            var wall = Wall(gun.position.z + 0.3f);
            var retract = PullBack(settings, gun);
            Assert.That(retract.IsAtRest, Is.False);

            Object.DestroyImmediate(wall);
            Physics.SyncTransforms();
            gun.SetPositionAndRotation(start, Quaternion.identity);
            PullBack(settings, gun, retract);

            Assert.That(retract.IsAtRest, Is.True);
            AssertNear(gun.position, start);
        }

        [Test]
        public void TheGunIsNotPulledBackWhileProneSwimmingOrInParkour()
        {
            Assert.That(CharacterWeaponHold.RetractsFromWalls(Walking(), false), Is.True);
            Assert.That(CharacterWeaponHold.RetractsFromWalls(Walking(), true), Is.False);
            Assert.That(
                CharacterWeaponHold.RetractsFromWalls(
                    new CharacterPoseParameters(1f, false, false, CharacterPose.CoverNone, false, false, CharacterPose.NoWeapon, swimming: true), false),
                Is.False);
            Assert.That(
                CharacterWeaponHold.RetractsFromWalls(
                    new CharacterPoseParameters(
                        1f, false, false, CharacterPose.CoverNone, false, false, CharacterPose.NoWeapon, parkour: CharacterPose.ParkourWallClimb),
                    false),
                Is.False);
        }

        [Test]
        public void RetractingNothingLeavesTheGunWhereItWas()
        {
            var gun = CreateGun();
            var start = gun.position;

            CharacterWeaponHold.Retract(gun, gun.position, gun.TransformPoint(_muzzleLocal), 0f, 0f);

            AssertNear(gun.position, start);
            Assert.That(Quaternion.Angle(gun.rotation, Quaternion.identity), Is.LessThan(0.01f));
            Assert.Throws<ArgumentNullException>(() => CharacterWeaponHold.Retract(null, Vector3.zero, Vector3.forward, 0f, 0f));
        }

        [Test]
        public void TheAnimatedChestLeavesOutTheTiltAndTheLiftOfTheBody()
        {
            var rig = Track(new GameObject("Rig")).transform;
            rig.SetPositionAndRotation(new Vector3(5f, 2f, 7f), Quaternion.Euler(0f, 90f, 10f));
            var chest = rig.position + (rig.rotation * new Vector3(0.1f, 1.3f, 0f));

            // リグの根が 0.2 上がり、リグの中で腰が 0.05 下がっている。
            var animated = CharacterWeaponHold.AnimatedChest(chest, rig.rotation * Quaternion.Euler(0f, 15f, 0f), rig, 0.15f, 0.2f);

            Assert.That(Vector3.Distance(animated.position, new Vector3(0.1f, 1.35f, 0f)), Is.LessThan(1e-3f));
            Assert.That(Quaternion.Angle(animated.rotation, Quaternion.Euler(0f, 15f, 0f)), Is.LessThan(0.1f));
        }

        [Test]
        public void TheSwayWeakensWhileAimingAndStopsInOtherMoves()
        {
            var settings = CreateSettings();

            Assert.That(CharacterWeaponHold.SwayTarget(settings, Walking(), false), Is.EqualTo(1f));
            Assert.That(CharacterWeaponHold.SwayTarget(settings, Walking(aim: true), false), Is.EqualTo(0.3f));
            Assert.That(CharacterWeaponHold.SwayTarget(settings, Walking(aim: true, slide: true), false), Is.EqualTo(0f));
            Assert.That(CharacterWeaponHold.SwayTarget(settings, Walking(), true), Is.EqualTo(0f));
        }

        [Test]
        public void TheDefaultPosesAreTheRiflesAndTheHandguns()
        {
            var settings = CreateSettings();
            var rifle = settings.PoseFor("any", WeaponCategory.AssaultRifle);
            Assert.That(rifle, Is.SameAs(settings.DefaultPose));
            Assert.That(rifle.Grip, Is.EqualTo(Vector3.zero));
            Assert.That(rifle.GripTiltDegrees, Is.EqualTo(10f));
            Assert.That(rifle.RaisedForward, Is.EqualTo(0.32f));
            Assert.That(rifle.UsesLeftHand, Is.True);
            Assert.That(rifle.HasSupport, Is.False);
            Assert.That(rifle.SlidesSupport, Is.True);
            Assert.That(rifle.LeftFingers, Is.EqualTo(new Vector3(0.7f, 0f, 1f)));
            Assert.That(rifle.LeftThumb, Is.EqualTo(new Vector3(-1f, 0.4f, 0f)));
            Assert.That(rifle.LeftElbowUnder, Is.EqualTo(1f));

            var handgun = settings.PoseFor("any", WeaponCategory.Handgun);
            Assert.That(handgun.GripTiltDegrees, Is.EqualTo(10f));
            Assert.That(handgun.RaisedForward, Is.EqualTo(0.44f));
            Assert.That(handgun.HasSupport, Is.True);
            Assert.That(handgun.Support, Is.EqualTo(new Vector3(-0.02f, -0.01f, 0.02f)));
            Assert.That(handgun.SlidesSupport, Is.False);
            Assert.That(handgun.LeftFingers, Is.EqualTo(new Vector3(0.4f, 0f, 1f)));
            Assert.That(handgun.LeftThumb, Is.EqualTo(Vector3.up));
            Assert.That(handgun.LeftElbowUnder, Is.EqualTo(0f));
        }

        [Test]
        public void AWeaponsPoseWinsOverItsCategorys()
        {
            var settings = CreateSettings();
            var own = new WeaponHoldPose();
            var category = new WeaponHoldPose();
            settings.SetCategory(WeaponCategory.Handgun, category);
            settings.SetWeapon("pistol", own);

            Assert.That(settings.PoseFor("pistol", WeaponCategory.Handgun), Is.SameAs(own));
            Assert.That(settings.PoseFor("other", WeaponCategory.Handgun), Is.SameAs(category));

            settings.SetWeapon("pistol", null);
            settings.SetCategory(WeaponCategory.Handgun, null);
            Assert.That(settings.PoseFor("pistol", WeaponCategory.Handgun), Is.SameAs(settings.DefaultPose));
            Assert.Throws<ArgumentException>(() => settings.SetWeapon(string.Empty, own));
        }

        [Test]
        public void ADirectionOfNoLengthFallsBackToTheDefault()
        {
            var pose = new WeaponHoldPose { LeftFingers = Vector3.zero, LeftThumb = Vector3.zero };

            Assert.That(pose.LeftFingers, Is.EqualTo(WeaponHoldPose.DefaultLeftFingers));
            Assert.That(pose.LeftThumb, Is.EqualTo(WeaponHoldPose.DefaultLeftThumb));
        }

        [Test]
        public void ItAttachesOnlyWhenTheSettingsTurnItOn()
        {
            var content = Track(ScriptableObject.CreateInstance<GameContent>());
            GameContent.Use(content);
            var settings = CreateSettings();
            content.CharacterWeaponHold = settings;
            var character = CreateEnemy().gameObject.AddComponent<CharacterAnimator>();

            Assert.That(CharacterWeaponHold.AttachIfEnabled(character), Is.False);
            Assert.That(character.GetComponent<CharacterWeaponHold>(), Is.Null);

            settings.AttachToCharacters = true;
            Assert.That(CharacterWeaponHold.AttachIfEnabled(character), Is.True);
            Assert.That(CharacterWeaponHold.AttachIfEnabled(character), Is.False, "it is not attached twice");
            Assert.That(character.GetComponents<CharacterWeaponHold>().Length, Is.EqualTo(1));
        }

        [Test]
        public void ABodyThatHoldsNoGunIsNotSupported()
        {
            var character = Track(new GameObject("Body")).AddComponent<CharacterAnimator>();

            Assert.That(CharacterWeaponHold.Supports(character), Is.False);
            Assert.That(CharacterWeaponHold.Supports(null), Is.False);
        }

        [Test]
        public void ARigThatIsNotHumanKeepsTheEnemysGun()
        {
            var enemy = CreateEnemy();
            var view = enemy.gameObject.AddComponent<EnemyWeaponView>();
            var character = enemy.gameObject.AddComponent<CharacterAnimator>();
            var rig = Track(new GameObject("FakeRig"));
            rig.AddComponent<Animator>();
            character.RigPrefab = rig;
            Assert.That(character.TryBind(), Is.True);
            Assert.That(character.BuildRig(), Is.True);
            var hold = enemy.gameObject.AddComponent<CharacterWeaponHold>();
            hold.Settings = CreateSettings();
            var catalog = Track(ScriptableObject.CreateInstance<ViewmodelCatalog>());
            var gun = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            catalog.SetWeapons(new[] { new ViewmodelEntry(enemy.Weapon.Spec.Id, gun, Vector3.zero, null) });
            hold.Catalog = catalog;
            view.Refresh(0.016f);

            hold.Refresh(0.016f);

            Assert.That(hold.Model, Is.Null);
            Assert.That(hold.Weight, Is.EqualTo(0f));
            Assert.That(view.HidesModel, Is.False);
            Assert.That(view.Root.Find(EnemyWeaponView.ModelName).GetComponent<Renderer>().enabled, Is.True);
        }

        private static CharacterPoseParameters Walking(bool aim = false, bool slide = false)
        {
            return new CharacterPoseParameters(1f, false, aim, CharacterPose.CoverNone, false, false, CharacterPose.NoWeapon, slide);
        }

        private CharacterWeaponHoldSettings CreateSettings()
        {
            return Track(ScriptableObject.CreateInstance<CharacterWeaponHoldSettings>());
        }

        // ほかのテストの物と当たらないよう、原点から離して置く。
        private Transform CreateGun()
        {
            var gun = Track(new GameObject("Gun")).transform;
            gun.SetPositionAndRotation(new Vector3(600f, 1.4f, 600f), Quaternion.identity);
            return gun;
        }

        private GameObject Wall(float faceZ)
        {
            var wall = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            wall.transform.position = new Vector3(600f, 1.4f, faceZ + 0.5f);
            Physics.SyncTransforms();
            return wall;
        }

        private static WeaponRetract PullBack(CharacterWeaponHoldSettings settings, Transform gun, WeaponRetract retract = null)
        {
            retract ??= new WeaponRetract(settings.ToWeaponRetractSpec());
            var grip = gun.position;
            var muzzle = gun.TransformPoint(_muzzleLocal);
            var wall = new WeaponWallProbe().Measure(
                grip, muzzle, settings.WallProbeBeyondMuzzle, settings.WallProbeRadius, settings.WallMask, null, gun);
            retract.Tick(0.016f, Vector3.Distance(grip, muzzle), wall);
            CharacterWeaponHold.Retract(gun, grip, muzzle, retract.RetractMeters, retract.LowerDegrees);
            return retract;
        }

        private static void AssertNear(Vector3 actual, Vector3 expected)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(1e-4f), $"expected {expected} but was {actual}");
        }

        private EnemyAgent CreateEnemy()
        {
            var rifle = Track(ScriptableObject.CreateInstance<WeaponDefinition>());
            rifle.name = "Rifle";
            WeaponAssets.Configure(rifle, TestWeapons.RifleSpec());
            var host = Track(GameObject.CreatePrimitive(PrimitiveType.Capsule));
            host.transform.position = new Vector3(800f, 1f, 800f);
            var agent = host.AddComponent<EnemyAgent>();
            agent.WeaponDefinition = rifle;
            agent.Id = "enemy-1";
            host.GetComponent<Damageable>().Initialize("enemy-1", 100);
            agent.ApplySpec(new EnemySpec(10f, 6f, 1f, 2f, 0.5f, archetype: EnemyArchetype.Rifleman));
            Assert.That(agent.TryInitialize(), Is.True);
            return agent;
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}

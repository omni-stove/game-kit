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

using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Shooter.Core;
using Shooter.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // 引き・上げ・崩し・振りの計算は Shooter.Core の WeaponWallClearanceTests、WeaponReloadPoseTests、WeaponRunHoldTests が確かめる。
    public sealed class ViewmodelHandlingTests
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
        public void TheDefaultHandlingAttachesNothingAndHoldsTheTunedValues()
        {
            var settings = Track(ScriptableObject.CreateInstance<ViewmodelHandlingSettings>());

            Assert.That(settings.ClearsWalls, Is.False);
            Assert.That(settings.LowersOnReload, Is.False);
            Assert.That(settings.SwingsOnMove, Is.False);
            Assert.That(settings.WallMaxPullMeters, Is.EqualTo(0.3f));
            Assert.That(settings.WallMaxTiltDegrees, Is.EqualTo(70f));
            Assert.That(settings.WallProbeRadius, Is.EqualTo(0.04f));
            Assert.That(settings.WallSkinMeters, Is.EqualTo(0.05f));
            Assert.That(settings.WallSharpness, Is.EqualTo(18f));
            Assert.That(settings.ReloadDropMeters, Is.EqualTo(0.01f));
            Assert.That(settings.ReloadPitchUpDegrees, Is.EqualTo(18f));
            Assert.That(settings.ReloadRollRightDegrees, Is.EqualTo(35f));
            Assert.That(settings.ReloadBumpMeters, Is.EqualTo(0.025f));
            Assert.That(settings.ReloadSharpness, Is.EqualTo(14f));
            Assert.That(settings.MoveSwingMeters, Is.EqualTo(0.02f));
            Assert.That(settings.HoldSwingMeters, Is.EqualTo(0.05f));
            Assert.That(settings.MoveSwingYawDegrees, Is.EqualTo(4f));
            Assert.That(settings.HoldSwingYawDegrees, Is.EqualTo(9f));
            Assert.That(settings.SwingRollDegrees, Is.EqualTo(5f));
            Assert.That(settings.HoldEuler, Is.EqualTo(new Vector3(-6f, -38f, 14f)));
            Assert.That(settings.HoldOffset, Is.EqualTo(new Vector3(-0.03f, -0.05f, -0.02f)));
            Assert.That(settings.HoldRaiseSharpness, Is.EqualTo(9f));
            Assert.That(settings.HoldReturnSharpness, Is.EqualTo(22f));

            var spec = settings.ToReloadPoseSpec();
            Assert.That(spec.MagazineOutProgress, Is.EqualTo(WeaponReloadPoseSpec.DefaultMagazineOutProgress));
            Assert.That(spec.RegripProgress, Is.EqualTo(WeaponReloadPoseSpec.DefaultRegripProgress));
            settings.MagazineInProgress = 0.1f;
            Assert.Throws<InvalidOperationException>(() => settings.ToReloadPoseSpec());
        }

        [Test]
        public void TheDefaultRunHoldAttachesNothingAndHoldsTheTunedValues()
        {
            var settings = Track(ScriptableObject.CreateInstance<CharacterRunHoldSettings>());

            Assert.That(settings.AttachToPlayers, Is.False);
            Assert.That(settings.FullStrideMeters, Is.EqualTo(0.6f));
            Assert.That(settings.FullSwingSpeed, Is.EqualTo(5f));
            Assert.That(settings.RaiseSharpness, Is.EqualTo(9f));
            Assert.That(settings.ReturnSharpness, Is.EqualTo(22f));
            Assert.That(settings.SwingSharpness, Is.EqualTo(18f));
            Assert.That(settings.MoveSwingMeters, Is.EqualTo(0.035f));
            Assert.That(settings.HoldSwingMeters, Is.EqualTo(0.06f));
            Assert.That(settings.MoveSwingYawDegrees, Is.EqualTo(7f));
            Assert.That(settings.HoldSwingYawDegrees, Is.EqualTo(12f));
            Assert.That(settings.SwingRollDegrees, Is.EqualTo(6f));
            Assert.That(settings.PitchShare, Is.EqualTo(0.3f));
            Assert.That(settings.HoldPosition, Is.EqualTo(new Vector3(0.17f, 1.05f, 0.24f)));
            Assert.That(settings.HoldEuler, Is.EqualTo(new Vector3(-28f, -48f, 0f)));
            settings.FullSwingSpeed = 0f;
            Assert.Throws<InvalidOperationException>(() => settings.ToRunHoldSpec());
        }

        [Test]
        public void TheDefaultArmsHaveNoModelAndHoldTheTunedValues()
        {
            var settings = Track(ScriptableObject.CreateInstance<FirstPersonArmsSettings>());

            Assert.That(settings.ArmsPrefab, Is.Null);
            Assert.That(settings.RightRendererName, Is.EqualTo("RightArm"));
            Assert.That(settings.LeftRendererName, Is.EqualTo("LeftArm"));
            Assert.That(settings.MagazinePartName, Is.EqualTo("Magazine"));
            Assert.That(settings.Shoulder, Is.EqualTo(new Vector3(0.2f, -0.28f, -0.1f)));
            Assert.That(settings.Elbow, Is.EqualTo(new Vector3(0.5f, -0.8f, -0.2f)));
            Assert.That(settings.PalmDepthMeters, Is.EqualTo(0.025f));
            Assert.That(settings.GunGripPitchDegrees, Is.EqualTo(20f));
            Assert.That(settings.Muzzle, Is.EqualTo(new Vector3(0f, 0f, 0.3f)));
            Assert.That(settings.SupportFraction, Is.EqualTo(0.5f));
            Assert.That(settings.SupportDropMeters, Is.EqualTo(0.03f));
            Assert.That(settings.HandgunSupport, Is.EqualTo(new Vector3(-0.02f, -0.02f, 0.02f)));
            Assert.That(settings.HandgunMagazine, Is.EqualTo(new Vector3(-0.02f, -0.02f, 0.03f)));
            Assert.That(settings.LongGunMagazine, Is.EqualTo(new Vector3(-0.03f, 0.01f, 0.35f)));
            Assert.That(settings.AwayOffset, Is.EqualTo(new Vector3(-0.14f, -0.28f, -0.12f)));
            Assert.That(settings.HandSharpness, Is.EqualTo(30f));
        }

        [Test]
        public void TheViewmodelPartsAttachOnlyWhenTheSettingsTurnThemOn()
        {
            var content = Track(ScriptableObject.CreateInstance<GameContent>());
            GameContent.Use(content);
            var handling = Track(ScriptableObject.CreateInstance<ViewmodelHandlingSettings>());
            var arms = Track(ScriptableObject.CreateInstance<FirstPersonArmsSettings>());
            content.ViewmodelHandling = handling;
            content.FirstPersonArms = arms;
            var presenter = Track(new GameObject("Player")).AddComponent<ViewmodelPresenter>();

            ViewmodelHandling.AttachIfEnabled(presenter);
            Assert.That(presenter.GetComponent<ViewmodelWallClearance>(), Is.Null);
            Assert.That(presenter.GetComponent<ViewmodelReloadPose>(), Is.Null);
            Assert.That(presenter.GetComponent<ViewmodelRunHold>(), Is.Null);
            Assert.That(presenter.GetComponent<FirstPersonArms>(), Is.Null);

            handling.ClearsWalls = true;
            handling.LowersOnReload = true;
            handling.SwingsOnMove = true;
            arms.ArmsPrefab = Track(new GameObject("Arms"));
            ViewmodelHandling.AttachIfEnabled(presenter);
            ViewmodelHandling.AttachIfEnabled(presenter);
            Assert.That(presenter.GetComponents<ViewmodelWallClearance>(), Has.Length.EqualTo(1));
            Assert.That(presenter.GetComponents<ViewmodelReloadPose>(), Has.Length.EqualTo(1));
            Assert.That(presenter.GetComponents<ViewmodelRunHold>(), Has.Length.EqualTo(1));
            Assert.That(presenter.GetComponents<FirstPersonArms>(), Has.Length.EqualTo(1));
            Assert.DoesNotThrow(() => ViewmodelHandling.AttachIfEnabled(null));
        }

        [Test]
        public void TheRunHoldAttachesOnlyToThePlayerWhenTheSettingsTurnItOn()
        {
            var content = Track(ScriptableObject.CreateInstance<GameContent>());
            GameContent.Use(content);
            var settings = Track(ScriptableObject.CreateInstance<CharacterRunHoldSettings>());
            content.CharacterRunHold = settings;
            settings.AttachToPlayers = true;
            var enemy = Track(new GameObject("Enemy")).AddComponent<CharacterAnimator>();
            var player = Track(new GameObject("Player"));
            player.AddComponent<PlayerMockBody>();
            var body = player.AddComponent<CharacterAnimator>();

            Assert.That(CharacterRunHold.AttachIfEnabled(enemy), Is.False, "only the player's body carries its gun this way");
            Assert.That(CharacterRunHold.AttachIfEnabled(body), Is.True);
            Assert.That(CharacterRunHold.AttachIfEnabled(body), Is.False, "it is not attached twice");
            settings.AttachToPlayers = false;
            Assert.That(CharacterRunHold.AttachIfEnabled(Track(new GameObject("Other")).AddComponent<CharacterAnimator>()), Is.False);
        }

        [Test]
        public void TheViewmodelPartsRunInOrderAfterThePresenter()
        {
            var run = Order<ViewmodelRunHold>();
            var wall = Order<ViewmodelWallClearance>();
            var reload = Order<ViewmodelReloadPose>();
            var arms = Order<FirstPersonArms>();

            Assert.That(run, Is.GreaterThan(0), "the presenter places the weapon at the default order");
            Assert.That(run, Is.LessThan(wall), "the wall is measured at the held gun's tip");
            Assert.That(wall, Is.LessThan(reload), "the wall clearance resets the weapon's turn before it is measured");
            Assert.That(reload, Is.LessThan(arms), "the hands meet the weapon where it ends up");
        }

        [Test]
        public void TheBodyRunHoldRunsAfterTheMockBodyAndBeforeTheWeaponHold()
        {
            Assert.That(Order<CharacterRunHold>(), Is.GreaterThan(Order<PlayerMockBody>()));
            Assert.That(Order<CharacterRunHold>(), Is.LessThan(Order<CharacterWeaponHold>()));
        }

        [Test]
        public void WithoutAWeaponShownThePartsDoNothing()
        {
            var player = Track(new GameObject("Player"));
            player.AddComponent<ViewmodelPresenter>();
            var wall = player.AddComponent<ViewmodelWallClearance>();
            var reload = player.AddComponent<ViewmodelReloadPose>();
            var run = player.AddComponent<ViewmodelRunHold>();
            var arms = player.AddComponent<FirstPersonArms>();

            Assert.DoesNotThrow(() => wall.Refresh(0.016f));
            Assert.DoesNotThrow(() => reload.Refresh(0.016f));
            Assert.DoesNotThrow(() => run.Refresh(0.016f));
            Assert.DoesNotThrow(() => arms.Refresh(0.016f));
            Assert.That(wall.PullMeters, Is.EqualTo(0f));
            Assert.That(reload.MagazineHand, Is.EqualTo(0f));
            Assert.That(run.HoldWeight, Is.EqualTo(0f));
            Assert.That(arms.Arms, Is.Null);
        }

        private static int Order<T>()
        {
            return typeof(T).GetCustomAttribute<DefaultExecutionOrder>().order;
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}

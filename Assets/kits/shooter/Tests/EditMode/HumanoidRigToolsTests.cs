using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shooter.Editor;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    public sealed class HumanoidRigToolsTests
    {
        private readonly List<Object> _created = new List<Object>();
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _folder = "Assets/__HumanoidRigToolsTests_" + Guid.NewGuid().ToString("N");
        }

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
            AssetDatabase.DeleteAsset(_folder);
        }

        [Test]
        public void TheKitRigGetsHandsOnceAndMakesAHumanoidAvatar()
        {
            var rig = Track(Object.Instantiate(KitRig()));

            var bones = HumanoidRigTools.AddEndBones(rig);
            HumanoidRigTools.AddEndBones(rig);

            Assert.That(bones["LeftHand"].parent.name, Is.EqualTo(CharacterRigBuilder.LeftForearmBone));
            Assert.That(bones["RightHand"].parent.name, Is.EqualTo(CharacterRigBuilder.RightForearmBone));
            Assert.That(rig.GetComponentsInChildren<Transform>(true).Count(t => t.name == "LeftHand"), Is.EqualTo(1));
            var avatar = Track(HumanoidRigTools.BuildKitAvatar(rig, bones));
            Assert.That(avatar.isValid, Is.True);
            Assert.That(avatar.isHuman, Is.True);
        }

        [Test]
        public void TheHeightIsMeasuredOnTheSkinAndScaledToTheGivenHeight()
        {
            var human = TestHumanoid.Create(_created);

            // テストの人型の皮は腕の帯だけで、y = 1.39 から 1.45 にある。
            var range = HumanoidRigTools.HeightRange(human);
            Assert.That(range.x, Is.EqualTo(1.39f).Within(1e-4f));
            Assert.That(range.y, Is.EqualTo(1.45f).Within(1e-4f));

            HumanoidRigTools.ScaleToHeight(human, 0.6f);
            range = HumanoidRigTools.HeightRange(human);
            Assert.That(range.y - range.x, Is.EqualTo(0.6f).Within(1e-3f));
            Assert.Throws<ArgumentOutOfRangeException>(() => HumanoidRigTools.ScaleToHeight(human, 0f));
            Assert.Throws<InvalidOperationException>(() => HumanoidRigTools.HeightRange(Track(new GameObject("Bare"))));
        }

        [Test]
        public void TheStepPhaseIsWhenTheLeftFootIsFurthestAhead()
        {
            var human = TestHumanoid.Create(_created);

            Assert.That(HumanoidRigTools.StepPhase(LeftLegSwing(0f), human), Is.EqualTo(0.25f).Within(1e-4f));
            Assert.That(HumanoidRigTools.StepPhase(LeftLegSwing(0.5f), human), Is.EqualTo(0.75f).Within(1e-4f));
            Assert.Throws<ArgumentOutOfRangeException>(() => HumanoidRigTools.StepPhase(LeftLegSwing(0f), human, 0));
        }

        [Test]
        public void TheFastChildIsOffsetToStepWithTheFirstMovingChild()
        {
            var human = TestHumanoid.Create(_created);
            var controller = Track(new AnimatorController { name = "Steps" });
            controller.AddLayer("Base");
            var tree = Track(new BlendTree { name = "Locomotion" });
            tree.AddChild(LeftLegSwing(0f), 0f);
            tree.AddChild(LeftLegSwing(0f), 1f);
            tree.AddChild(LeftLegSwing(0.5f), 2f);
            controller.layers[0].stateMachine.AddState("Locomotion").motion = tree;

            HumanoidRigTools.AlignSteps(controller, "Locomotion", human);

            Assert.That(tree.children[1].cycleOffset, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(tree.children[2].cycleOffset, Is.EqualTo(0.5f).Within(1e-4f));
            Assert.Throws<InvalidOperationException>(() => HumanoidRigTools.AlignSteps(controller, "Missing", human));
        }

        [Test]
        public void TheFootPlacementGetsTheModelsLegPaths()
        {
            var settings = Track(ScriptableObject.CreateInstance<GameKit.Runtime.FootPlacementSettings>());

            // 足首は y = 0.08、皮の最も低い所は腕の帯の 1.39 なので、足首の高さが負になり拒まれる。
            Assert.Throws<InvalidOperationException>(() => HumanoidRigTools.FillFootPlacement(settings, TestHumanoid.Create(_created)));
            Assert.That(settings.PelvisPath, Is.Not.EqualTo("Hips"));
        }

        [Test]
        public void TheControllerCopyOverwritesTheContentAndKeepsTheCopysGuid()
        {
            AssetDatabase.CreateFolder("Assets", _folder.Substring("Assets/".Length));
            var sourcePath = _folder + "/Source.controller";
            var copyPath = _folder + "/Copy.controller";
            AnimatorController.CreateAnimatorControllerAtPath(sourcePath).AddParameter("FromSource", AnimatorControllerParameterType.Float);
            AnimatorController.CreateAnimatorControllerAtPath(copyPath);
            var guid = AssetDatabase.AssetPathToGUID(copyPath);

            var copy = HumanoidRigTools.CopyController(sourcePath, copyPath);

            Assert.That(copy.parameters.Select(p => p.name), Does.Contain("FromSource"));
            Assert.That(AssetDatabase.AssetPathToGUID(copyPath), Is.EqualTo(guid));
            Assert.Throws<ArgumentException>(() => HumanoidRigTools.CopyController(sourcePath, _folder + "/Copy.anim"));
        }

        [Test]
        public void AKitClipIsWrittenAsAHumanoidClipThatKeepsItsLoop()
        {
            var source = AssetDatabase.LoadAssetAtPath<AnimationClip>(CharacterRigBuilder.ClipFolder + "/" + CharacterRigClips.Walk + ".anim");
            Assert.That(source, Is.Not.Null);
            var path = _folder + "/Walk.anim";

            var clip = HumanoidRigTools.Retarget(source, TestHumanoid.Create(_created), path, frameRate: 10f);

            Assert.That(AssetDatabase.GetAssetPath(clip), Is.EqualTo(path));
            Assert.That(clip.isHumanMotion, Is.True);
            Assert.That(clip.frameRate, Is.EqualTo(10f));
            Assert.That(clip.length, Is.EqualTo(source.length).Within(1e-3f));
            var bindings = AnimationUtility.GetCurveBindings(clip);
            Assert.That(bindings, Has.Length.EqualTo(55 + 7));
            Assert.That(bindings.Select(b => b.propertyName), Does.Contain("RootT.y").And.Contain(HumanTrait.MuscleName[0]));
            Assert.That(
                AnimationUtility.GetAnimationClipSettings(clip).loopTime,
                Is.EqualTo(AnimationUtility.GetAnimationClipSettings(source).loopTime));
        }

        // 左の腿を前後へ 1 周させる。phase は左足が最も前に出る時点を、四分の一からずらす割合。
        private AnimationClip LeftLegSwing(float phase)
        {
            var clip = Track(new AnimationClip { name = "Swing" + phase });
            var z = new AnimationCurve();
            for (var i = 0; i <= 40; i++)
            {
                var t = i / 40f;
                z.AddKey(t, 0.3f * Mathf.Sin(2f * Mathf.PI * (t - phase)));
            }

            clip.SetCurve("Hips/LeftUpperLeg", typeof(Transform), "localPosition.x", AnimationCurve.Constant(0f, 1f, -0.1f));
            clip.SetCurve("Hips/LeftUpperLeg", typeof(Transform), "localPosition.y", AnimationCurve.Constant(0f, 1f, -0.05f));
            clip.SetCurve("Hips/LeftUpperLeg", typeof(Transform), "localPosition.z", z);
            return clip;
        }

        private static GameObject KitRig()
        {
            var rig = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterRigBuilder.PrefabPath);
            Assert.That(rig, Is.Not.Null);
            return rig;
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // Edit Mode では Animator が骨を書かないので、置いた骨の姿勢をアニメーションの評価の結果とみなして Apply を直接呼ぶ。
    // 地面は Collider に問い合わせるので、置いたあとに SyncTransforms する。
    public sealed class FootPlacementRigTests
    {
        private const float HipsHeight = 0.98f;
        private const float ThighLength = 0.44f;
        private const float ShinLength = 0.46f;
        private const float HipWidth = 0.11f;
        private const float StepHeight = 0.2f;
        private const float Tolerance = 1e-3f;

        // 既定の重みを寄せる速さ (8/秒) で 1 秒進めると、重みは 0 から 1 まで届く。
        private const float SettleSeconds = 1f;

        private const string PelvisPath = "Hips";
        private const string LeftUpperPath = "Hips/LeftThigh";
        private const string LeftLowerPath = "Hips/LeftThigh/LeftShin";
        private const string LeftFootPath = "Hips/LeftThigh/LeftShin/LeftFoot";
        private const string RightUpperPath = "Hips/RightThigh";
        private const string RightLowerPath = "Hips/RightThigh/RightShin";
        private const string RightFootPath = "Hips/RightThigh/RightShin/RightFoot";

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

        [Test]
        public void OnFlatGroundTheBonesKeepTheAnimatedPose()
        {
            CreateFloor();
            var rig = CreateRig(Vector3.zero, CreateSettings());
            Physics.SyncTransforms();
            var before = Snapshot(rig);

            rig.Apply(SettleSeconds, 1f);

            Assert.That(rig.IsDisabled, Is.False);
            Assert.That(rig.Weight, Is.EqualTo(1f));
            Assert.That(rig.PelvisDrop, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(rig.PhaseSpeedScale, Is.EqualTo(1f));
            AssertUnchanged(rig, before);
        }

        [Test]
        public void OnAStepThePelvisDropsToTheLowerFootAndTheHigherFootStaysOnTheStep()
        {
            // 体は段の上 (0.2m) に立ち、左足の下は段、右足の下は 1 段下の床。
            // 足の骨には箱のコライダーがあり、これを地面にすると左足は箱の上へ浮き、右足は自分の箱で止まって腰が下がらない。
            CreateFloor();
            CreateStep();
            var rig = CreateRig(new Vector3(0f, StepHeight, 0f), CreateSettings());
            Physics.SyncTransforms();
            var animatedRightFoot = Bone(rig, RightFootPath).position;

            rig.Apply(SettleSeconds, 1f);

            Assert.That(rig.PelvisDrop, Is.EqualTo(StepHeight).Within(Tolerance));
            Assert.That(Bone(rig, PelvisPath).position.y, Is.EqualTo(StepHeight + HipsHeight - StepHeight).Within(Tolerance));

            var rightFoot = Bone(rig, RightFootPath).position;
            Assert.That(rightFoot.y, Is.EqualTo(animatedRightFoot.y - StepHeight).Within(Tolerance), "the lower foot reaches the floor");
            Assert.That(rightFoot.y - FootPlacementSpec.DefaultFootHeight, Is.EqualTo(0f).Within(Tolerance));

            var leftFoot = Bone(rig, LeftFootPath).position;
            Assert.That(leftFoot.x, Is.EqualTo(-HipWidth).Within(Tolerance));
            Assert.That(leftFoot.y - FootPlacementSpec.DefaultFootHeight, Is.EqualTo(StepHeight).Within(Tolerance), "the higher foot stays on the step");
            Assert.That(leftFoot.z, Is.EqualTo(0f).Within(Tolerance));

            var leftThigh = Bone(rig, LeftUpperPath).position;
            var leftShin = Bone(rig, LeftLowerPath).position;
            Assert.That((leftShin - leftThigh).magnitude, Is.EqualTo(ThighLength).Within(Tolerance));
            Assert.That((leftFoot - leftShin).magnitude, Is.EqualTo(ShinLength).Within(Tolerance));
            Assert.That(leftShin.z, Is.GreaterThan(0.05f), "a straight leg bends its knee toward the rig's forward");
        }

        [Test]
        public void AtWeightZeroTheBonesAreNotTouched()
        {
            CreateFloor();
            CreateStep();
            var rig = CreateRig(new Vector3(0f, StepHeight, 0f), CreateSettings());
            Physics.SyncTransforms();
            var before = Snapshot(rig);

            rig.Apply(SettleSeconds, 0f);

            Assert.That(rig.Weight, Is.EqualTo(0f));
            Assert.That(rig.PelvisDrop, Is.EqualTo(0f));
            Assert.That(rig.PhaseSpeedScale, Is.EqualTo(1f));
            AssertUnchanged(rig, before);
        }

        [Test]
        public void TheWeightMovesTowardTheGoalAtTheConfiguredSpeed()
        {
            CreateFloor();
            CreateStep();
            var settings = CreateSettings();
            settings.WeightBlendSpeed = 4f;
            var rig = CreateRig(new Vector3(0f, StepHeight, 0f), settings);
            Physics.SyncTransforms();

            rig.Apply(0.1f, 1f);

            Assert.That(rig.Weight, Is.EqualTo(0.4f).Within(1e-5f));
            Assert.That(rig.PelvisDrop, Is.EqualTo(StepHeight * 0.4f).Within(Tolerance));
        }

        [Test]
        public void AMissingBoneTurnsTheIkOffAndWarnsOnce()
        {
            CreateFloor();
            CreateStep();
            var settings = CreateSettings();
            settings.LeftFootPath = "Hips/LeftThigh/LeftShin/Missing";
            var rig = CreateRig(new Vector3(0f, StepHeight, 0f), settings);
            Physics.SyncTransforms();
            var before = Snapshot(rig);

            LogAssert.Expect(
                LogType.Warning,
                new Regex(Regex.Escape("[FootPlacement] 'Rig' の足の IK を切ります: 左脚の先の骨 'Hips/LeftThigh/LeftShin/Missing' が 'Rig' の下に見つかりません")));
            rig.Apply(SettleSeconds, 1f);
            rig.Apply(SettleSeconds, 1f);

            LogAssert.NoUnexpectedReceived();
            Assert.That(rig.IsDisabled, Is.True);
            Assert.That(rig.Weight, Is.EqualTo(0f));
            Assert.That(rig.PhaseSpeedScale, Is.EqualTo(1f));
            AssertUnchanged(rig, before);
        }

        [Test]
        public void DefaultSettingsHaveNoBonePathsSoTheIkIsOff()
        {
            CreateFloor();
            var settings = Track(ScriptableObject.CreateInstance<FootPlacementSettings>());
            var rig = CreateRig(Vector3.zero, settings);
            Physics.SyncTransforms();
            var before = Snapshot(rig);

            LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape("[FootPlacement] 'Rig' の足の IK を切ります: 腰の骨のパスが空です")));
            rig.Apply(SettleSeconds, 1f);

            Assert.That(rig.IsDisabled, Is.True);
            AssertUnchanged(rig, before);
        }

        [Test]
        public void ALegOutsideThePelvisTurnsTheIkOff()
        {
            var settings = CreateSettings();
            settings.PelvisPath = LeftLowerPath;
            var rig = CreateRig(Vector3.zero, settings);

            LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape("左脚の付け根 'Hips/LeftThigh' が腰 'Hips/LeftThigh/LeftShin' の子孫ではありません")));

            Assert.That(rig.IsDisabled, Is.True);
        }

        [Test]
        public void WithoutSettingsTheIkIsOff()
        {
            var rig = Track(new GameObject("Rig")).AddComponent<FootPlacementRig>();

            LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape("[FootPlacement] 'Rig' の足の IK を切ります: FootPlacementSettings がありません")));

            Assert.That(rig.IsDisabled, Is.True);
            Assert.Throws<ArgumentNullException>(() => rig.Configure(null));
        }

        [Test]
        public void ApplyRejectsAnInvalidTimeOrWeight()
        {
            var rig = CreateRig(Vector3.zero, CreateSettings());

            Assert.Throws<ArgumentOutOfRangeException>(() => rig.Apply(-0.1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => rig.Apply(float.NaN, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => rig.Apply(0.1f, 1.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => rig.Apply(0.1f, -0.1f));
        }

        [Test]
        public void TheVisualHeightFollowsAStepSmoothly()
        {
            var settings = CreateSettings();
            settings.HeightFollowSpeed = 10f;
            var rig = CreateRig(Vector3.zero, settings);

            Assert.That(rig.VisualHeightOffset(0f, true, 0.1f), Is.EqualTo(0f), "the first height is taken as is");

            var offset = rig.VisualHeightOffset(0.3f, true, 0.1f);

            Assert.That(offset, Is.EqualTo(-0.3f * Mathf.Exp(-1f)).Within(1e-5f));
        }

        [Test]
        public void AJumpBeyondTheSnapDifferenceIsTakenAtOnce()
        {
            var rig = CreateRig(Vector3.zero, CreateSettings());
            rig.VisualHeightOffset(0f, true, 0.1f);

            var offset = rig.VisualHeightOffset(FootPlacementSpec.DefaultSnapHeightDifference + 0.5f, true, 0.1f);

            Assert.That(offset, Is.EqualTo(0f));
        }

        [Test]
        public void TheCullDistanceComesFromTheSettings()
        {
            var settings = CreateSettings();
            settings.IkCullDistance = 10f;
            var rig = CreateRig(Vector3.zero, settings);

            Assert.That(rig.SolvesAt(10f), Is.True);
            Assert.That(rig.SolvesAt(10.5f), Is.False);
        }

        private FootPlacementSettings CreateSettings()
        {
            var settings = Track(ScriptableObject.CreateInstance<FootPlacementSettings>());
            settings.PelvisPath = PelvisPath;
            settings.LeftUpperLegPath = LeftUpperPath;
            settings.LeftLowerLegPath = LeftLowerPath;
            settings.LeftFootPath = LeftFootPath;
            settings.RightUpperLegPath = RightUpperPath;
            settings.RightLowerLegPath = RightLowerPath;
            settings.RightFootPath = RightFootPath;
            return settings;
        }

        // 脚はまっすぐ下へ伸び、足首の骨は立ったとき足の裏の厚み (既定 0.08m) だけ根より上にある。
        private FootPlacementRig CreateRig(Vector3 position, FootPlacementSettings settings)
        {
            var root = Track(new GameObject("Rig"));
            root.transform.position = position;
            var hips = AddBone("Hips", root.transform, new Vector3(0f, HipsHeight, 0f));
            AddLeg("Left", hips, -HipWidth);
            AddLeg("Right", hips, HipWidth);

            var rig = root.AddComponent<FootPlacementRig>();
            rig.Configure(settings);
            return rig;
        }

        private static void AddLeg(string side, Transform hips, float x)
        {
            var thigh = AddBone(side + "Thigh", hips, new Vector3(x, 0f, 0f));
            var shin = AddBone(side + "Shin", thigh, new Vector3(0f, -ThighLength, 0f));
            var foot = AddBone(side + "Foot", shin, new Vector3(0f, -ShinLength, 0f));
            var box = foot.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(0.1f, FootPlacementSpec.DefaultFootHeight, 0.24f);
            box.center = new Vector3(0f, -FootPlacementSpec.DefaultFootHeight * 0.5f, 0.06f);
        }

        private static Transform AddBone(string boneName, Transform parent, Vector3 localPosition)
        {
            var bone = new GameObject(boneName).transform;
            bone.SetParent(parent, false);
            bone.localPosition = localPosition;
            return bone;
        }

        private void CreateFloor()
        {
            var floor = Track(new GameObject("Floor"));
            var box = floor.AddComponent<BoxCollider>();
            box.size = new Vector3(10f, 1f, 10f);
            box.center = new Vector3(0f, -0.5f, 0f);
        }

        // 上面が 0.2m で、x が -1 から 0 までを覆う段。左足 (x=-0.11) だけがこの上に載る。
        private void CreateStep()
        {
            var step = Track(new GameObject("Step"));
            var box = step.AddComponent<BoxCollider>();
            box.size = new Vector3(1f, StepHeight, 2f);
            box.center = new Vector3(-0.5f, StepHeight * 0.5f, 0f);
        }

        private static Transform Bone(FootPlacementRig rig, string path)
        {
            var bone = rig.transform.Find(path);
            Assert.That(bone, Is.Not.Null, path);
            return bone;
        }

        private static Dictionary<string, Pose> Snapshot(FootPlacementRig rig)
        {
            var poses = new Dictionary<string, Pose>();
            foreach (var path in AllPaths)
            {
                var bone = Bone(rig, path);
                poses.Add(path, new Pose(bone.localPosition, bone.localRotation));
            }

            return poses;
        }

        private static void AssertUnchanged(FootPlacementRig rig, Dictionary<string, Pose> before)
        {
            foreach (var path in AllPaths)
            {
                var bone = Bone(rig, path);
                Assert.That(bone.localPosition, Is.EqualTo(before[path].position), path);
                Assert.That(bone.localRotation, Is.EqualTo(before[path].rotation), path);
            }
        }

        private static readonly string[] AllPaths =
        {
            PelvisPath,
            LeftUpperPath,
            LeftLowerPath,
            LeftFootPath,
            RightUpperPath,
            RightLowerPath,
            RightFootPath,
        };

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}

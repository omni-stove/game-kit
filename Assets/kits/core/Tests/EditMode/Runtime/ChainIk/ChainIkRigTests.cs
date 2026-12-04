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
    // 鎖は根から +Y へまっすぐ伸びる、長さ 0.5m の骨 4 本 (関節 5 つ) にする。
    public sealed class ChainIkRigTests
    {
        private const float BoneLength = 0.5f;

        // まっすぐな鎖は FABRIK の掃き出しで曲がり始めるまでに反復を使うので、ChainIkTests と同じく反復を多めにする。
        private const int Iterations = 32;

        // 解法の許容誤差に、骨の回転を Transform へ書いて読み直す丸めの分を足す。
        private const float ReachTolerance = ChainIkSpec.DefaultTolerance + 1e-4f;

        private const float LengthTolerance = 1e-4f;

        // 既定の重みを寄せる速さ (8/秒) で 1 秒進めると、重みは 0 から 1 まで届く。
        private const float SettleSeconds = 1f;

        private const string RootPath = "Root";
        private const string FirstPath = "Root/B1";
        private const string SecondPath = "Root/B1/B2";
        private const string ThirdPath = "Root/B1/B2/B3";
        private const string TipPath = "Root/B1/B2/B3/Tip";

        private static readonly string[] AllPaths = { RootPath, FirstPath, SecondPath, ThirdPath, TipPath };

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
        public void TheTipReachesTheTargetAndTheBonesKeepTheirLengths()
        {
            var rig = CreateRig(CreateSettings());
            var target = CreatePoint("Target", new Vector3(1f, 1f, 0.5f));

            rig.Apply(target, null, 1f, SettleSeconds);

            Assert.That(rig.IsDisabled, Is.False);
            Assert.That(rig.Weight, Is.EqualTo(1f));
            Assert.That(rig.Reached, Is.True);
            Assert.That(Vector3.Distance(Bone(rig, TipPath).position, target.position), Is.LessThanOrEqualTo(ReachTolerance));
            Assert.That(Bone(rig, RootPath).position, Is.EqualTo(Vector3.zero));
            for (var i = 0; i < AllPaths.Length - 1; i++)
            {
                var length = Vector3.Distance(Bone(rig, AllPaths[i]).position, Bone(rig, AllPaths[i + 1]).position);
                Assert.That(length, Is.EqualTo(BoneLength).Within(LengthTolerance), AllPaths[i]);
            }
        }

        [Test]
        public void ThePoleChoosesTheSideAStraightChainBendsTo()
        {
            var rig = CreateRig(CreateSettings());

            // 目標が鎖の軸の上にあると曲がる向きが決まらないので、pole の側 (+Z) へ曲がる。
            rig.Apply(new Vector3(0f, 1f, 0f), new Vector3(0f, 1f, 1f), 1f, SettleSeconds);

            Assert.That(Bone(rig, FirstPath).position.z, Is.GreaterThan(0f));
            Assert.That(Bone(rig, SecondPath).position.z, Is.GreaterThan(0f));
            Assert.That(Bone(rig, ThirdPath).position.z, Is.GreaterThan(0f));
        }

        [Test]
        public void AtWeightZeroTheBonesAreNotTouched()
        {
            var rig = CreateRig(CreateSettings());
            var before = Snapshot(rig);

            rig.Apply(new Vector3(1f, 1f, 0.5f), null, 0f, SettleSeconds);

            Assert.That(rig.Weight, Is.EqualTo(0f));
            Assert.That(rig.Reached, Is.False);
            AssertUnchanged(rig, before);
        }

        [Test]
        public void TheWeightMovesTowardTheGoalAtTheConfiguredSpeed()
        {
            var settings = CreateSettings();
            settings.WeightBlendSpeed = 4f;
            var rig = CreateRig(settings);
            var target = new Vector3(1f, 1f, 0.5f);
            var startTip = Bone(rig, TipPath).position;

            rig.Apply(target, null, 1f, 0.1f);

            Assert.That(rig.Weight, Is.EqualTo(0.4f).Within(1e-5f));
            Assert.That(rig.Reached, Is.False);
            var tip = Bone(rig, TipPath).position;
            Assert.That(Vector3.Distance(tip, startTip), Is.GreaterThan(0.01f), "part of the turn is applied");
            Assert.That(Vector3.Distance(tip, target), Is.GreaterThan(ReachTolerance), "the tip has not reached the target yet");
        }

        [Test]
        public void RestorePutsTheBonesBackToTheAnimatedPose()
        {
            var rig = CreateRig(CreateSettings());
            var before = Snapshot(rig);

            rig.Apply(new Vector3(1f, 1f, 0.5f), new Vector3(1f, 1f, 1f), 1f, SettleSeconds);
            Assert.That(Bone(rig, FirstPath).localRotation, Is.Not.EqualTo(before[FirstPath].rotation), "the IK turned the bones");

            rig.Restore();

            AssertUnchanged(rig, before);
        }

        [Test]
        public void ATargetOnTheTipLeavesTheBonesAlone()
        {
            var rig = CreateRig(CreateSettings());
            var before = Snapshot(rig);

            rig.Apply(Bone(rig, TipPath).position, null, 1f, SettleSeconds);

            Assert.That(rig.Weight, Is.EqualTo(1f));
            Assert.That(rig.Reached, Is.True);
            AssertUnchanged(rig, before);
        }

        [Test]
        public void AMissingBoneTurnsTheIkOffAndWarnsOnce()
        {
            var settings = CreateSettings();
            settings.TipPath = "Root/B1/Missing";
            var rig = CreateRig(settings);
            var before = Snapshot(rig);

            LogAssert.Expect(
                LogType.Warning,
                new Regex(Regex.Escape("[ChainIk] 'Rig' の鎖の IK を切ります: 先端の骨 'Root/B1/Missing' が 'Rig' の下に見つかりません")));
            rig.Apply(new Vector3(1f, 1f, 0.5f), null, 1f, SettleSeconds);
            rig.Apply(new Vector3(1f, 1f, 0.5f), null, 1f, SettleSeconds);

            LogAssert.NoUnexpectedReceived();
            Assert.That(rig.IsDisabled, Is.True);
            Assert.That(rig.Weight, Is.EqualTo(0f));
            AssertUnchanged(rig, before);
        }

        [Test]
        public void DefaultSettingsHaveNoBonePathsSoTheIkIsOff()
        {
            var rig = CreateRig(Track(ScriptableObject.CreateInstance<ChainIkSettings>()));

            LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape("[ChainIk] 'Rig' の鎖の IK を切ります: 根の骨のパスが空です")));

            Assert.That(rig.IsDisabled, Is.True);
        }

        [Test]
        public void ATipOutsideTheRootTurnsTheIkOff()
        {
            var settings = CreateSettings();
            settings.RootPath = SecondPath;
            settings.TipPath = FirstPath;
            var rig = CreateRig(settings);

            LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape("先端 'Root/B1' が根 'Root/B1/B2' の子孫ではありません")));

            Assert.That(rig.IsDisabled, Is.True);
        }

        [Test]
        public void AChainOfOneBoneTurnsTheIkOff()
        {
            var settings = CreateSettings();
            settings.RootPath = ThirdPath;
            var rig = CreateRig(settings);

            LogAssert.Expect(
                LogType.Warning,
                new Regex(Regex.Escape("根 'Root/B1/B2/B3' から先端 'Root/B1/B2/B3/Tip' までの関節が 2 つで、3 つに足りません")));

            Assert.That(rig.IsDisabled, Is.True);
        }

        [Test]
        public void ADestroyedBoneTurnsTheIkOffAndWarnsOnce()
        {
            var rig = CreateRig(CreateSettings());
            rig.Apply(new Vector3(1f, 1f, 0.5f), null, 1f, SettleSeconds);
            rig.Restore();
            Object.DestroyImmediate(Bone(rig, ThirdPath).gameObject);

            LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape("[ChainIk] 'Rig' の鎖の IK を切ります: 骨が破棄されました")));
            rig.Apply(new Vector3(1f, 1f, 0.5f), null, 1f, SettleSeconds);
            rig.Apply(new Vector3(1f, 1f, 0.5f), null, 1f, SettleSeconds);

            LogAssert.NoUnexpectedReceived();
            Assert.That(rig.IsDisabled, Is.True);
            Assert.That(rig.Weight, Is.EqualTo(0f));
        }

        [Test]
        public void AnInvalidSpecTurnsTheIkOff()
        {
            var settings = CreateSettings();
            settings.name = "BadChain";
            settings.Iterations = 0;
            var rig = CreateRig(settings);
            var before = Snapshot(rig);

            LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape("[ChainIk] 'Rig' の鎖の IK を切ります: chain ik settings 'BadChain' are invalid")));
            rig.Apply(new Vector3(1f, 1f, 0.5f), null, 1f, SettleSeconds);

            Assert.That(rig.IsDisabled, Is.True);
            AssertUnchanged(rig, before);
        }

        [Test]
        public void WithoutSettingsTheIkIsOff()
        {
            var rig = Track(new GameObject("Rig")).AddComponent<ChainIkRig>();

            LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape("[ChainIk] 'Rig' の鎖の IK を切ります: ChainIkSettings がありません")));

            Assert.That(rig.IsDisabled, Is.True);
            Assert.Throws<ArgumentNullException>(() => rig.Configure(null));
        }

        [Test]
        public void ApplyRejectsInvalidArguments()
        {
            var rig = CreateRig(CreateSettings());

            Assert.Throws<ArgumentNullException>(() => rig.Apply(null, null, 1f, 0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => rig.Apply(new Vector3(float.NaN, 0f, 0f), null, 1f, 0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => rig.Apply(Vector3.one, new Vector3(0f, float.PositiveInfinity, 0f), 1f, 0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => rig.Apply(Vector3.one, null, 1.5f, 0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => rig.Apply(Vector3.one, null, -0.1f, 0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => rig.Apply(Vector3.one, null, 1f, -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => rig.Apply(Vector3.one, null, 1f, float.NaN));
        }

        private ChainIkSettings CreateSettings()
        {
            var settings = Track(ScriptableObject.CreateInstance<ChainIkSettings>());
            settings.Iterations = Iterations;
            settings.RootPath = RootPath;
            settings.TipPath = TipPath;
            return settings;
        }

        private ChainIkRig CreateRig(ChainIkSettings settings)
        {
            var root = Track(new GameObject("Rig"));
            var bone = AddBone("Root", root.transform, Vector3.zero);
            bone = AddBone("B1", bone, new Vector3(0f, BoneLength, 0f));
            bone = AddBone("B2", bone, new Vector3(0f, BoneLength, 0f));
            bone = AddBone("B3", bone, new Vector3(0f, BoneLength, 0f));
            AddBone("Tip", bone, new Vector3(0f, BoneLength, 0f));

            var rig = root.AddComponent<ChainIkRig>();
            rig.Configure(settings);
            return rig;
        }

        private Transform CreatePoint(string pointName, Vector3 position)
        {
            var point = Track(new GameObject(pointName)).transform;
            point.position = position;
            return point;
        }

        private static Transform AddBone(string boneName, Transform parent, Vector3 localPosition)
        {
            var bone = new GameObject(boneName).transform;
            bone.SetParent(parent, false);
            bone.localPosition = localPosition;
            return bone;
        }

        private static Transform Bone(ChainIkRig rig, string path)
        {
            var bone = rig.transform.Find(path);
            Assert.That(bone, Is.Not.Null, path);
            return bone;
        }

        private static Dictionary<string, Pose> Snapshot(ChainIkRig rig)
        {
            var poses = new Dictionary<string, Pose>();
            foreach (var path in AllPaths)
            {
                var bone = Bone(rig, path);
                poses.Add(path, new Pose(bone.localPosition, bone.localRotation));
            }

            return poses;
        }

        private static void AssertUnchanged(ChainIkRig rig, Dictionary<string, Pose> before)
        {
            foreach (var path in AllPaths)
            {
                var bone = Bone(rig, path);
                Assert.That(bone.localPosition, Is.EqualTo(before[path].position), path);
                Assert.That(bone.localRotation, Is.EqualTo(before[path].rotation), path);
            }
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}

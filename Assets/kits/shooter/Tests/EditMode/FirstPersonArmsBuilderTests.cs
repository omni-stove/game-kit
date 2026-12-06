using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shooter.Editor;
using Shooter.Runtime;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // 素材のモデルを持ち込めないので、腕を帯 1 本ずつで張った人型の骨格をテストの中で組む。
    public sealed class FirstPersonArmsBuilderTests
    {
        private readonly List<Object> _created = new List<Object>();
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _folder = "Assets/__FirstPersonArmsBuilderTests_" + Guid.NewGuid().ToString("N");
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
        public void TheArmsAreCutFromTheBodyAndTheBodyIsDropped()
        {
            var prefab = FirstPersonArmsBuilder.Build(CreateSkinnedHuman(), _folder + "/Arms.prefab", _folder + "/Meshes");

            var renderers = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Assert.That(renderers.Select(r => r.name), Is.EquivalentTo(new[]
            {
                FirstPersonArmsSettings.DefaultRightRendererName,
                FirstPersonArmsSettings.DefaultLeftRendererName,
            }));
            foreach (var renderer in renderers)
            {
                Assert.That(renderer.sharedMesh.triangles, Is.Not.Empty, renderer.name);
                Assert.That(AssetDatabase.GetAssetPath(renderer.sharedMesh), Does.StartWith(_folder + "/Meshes/"), renderer.name);
                Assert.That(renderer.updateWhenOffscreen, Is.True, renderer.name);
            }

            Assert.That(prefab.GetComponent<Animator>().runtimeAnimatorController, Is.Null);
            Assert.That(prefab.GetComponent<Animator>().cullingMode, Is.EqualTo(AnimatorCullingMode.AlwaysAnimate));
        }

        [Test]
        public void TheCutAtTheShoulderIsDrawnOutPastIt()
        {
            var prefab = FirstPersonArmsBuilder.Build(CreateSkinnedHuman(), _folder + "/Arms.prefab", _folder + "/Meshes");

            var right = prefab.transform.Find(FirstPersonArmsSettings.DefaultRightRendererName).GetComponent<SkinnedMeshRenderer>().sharedMesh;
            var left = prefab.transform.Find(FirstPersonArmsSettings.DefaultLeftRendererName).GetComponent<SkinnedMeshRenderer>().sharedMesh;

            // 肩は x = ±0.18、肘は ±0.46 にあり、切り口は肘から肩への向きにその 1.5 倍だけ伸びる。
            Assert.That(right.bounds.min.x, Is.LessThan(0.18f - 0.3f));
            Assert.That(left.bounds.max.x, Is.GreaterThan(-0.18f + 0.3f));
            Assert.That(right.bounds.max.x, Is.EqualTo(0.73f).Within(1e-3f), "the hand end, which was open before the cut, stays");
        }

        [Test]
        public void ARigWithoutAHumanoidOrASkinIsRefused()
        {
            var generic = Track(new GameObject("Generic"));
            generic.AddComponent<Animator>();

            Assert.Throws<InvalidOperationException>(() => FirstPersonArmsBuilder.Build(generic, _folder + "/Arms.prefab", _folder + "/Meshes"));
            Assert.Throws<ArgumentNullException>(() => FirstPersonArmsBuilder.Build(null, _folder + "/Arms.prefab", _folder + "/Meshes"));
        }

        private GameObject CreateSkinnedHuman()
        {
            var root = Track(new GameObject("Human"));
            var human = new List<HumanBone>();
            var skeleton = new List<SkeletonBone> { Skeleton(root.transform) };
            var bones = new List<Transform>();

            Transform Add(string name, Transform parent, Vector3 position)
            {
                var bone = new GameObject(name).transform;
                bone.SetParent(parent, false);
                bone.position = position;
                skeleton.Add(Skeleton(bone));
                human.Add(new HumanBone { boneName = name, humanName = HumanName(name), limit = new HumanLimit { useDefaultValues = true } });
                bones.Add(bone);
                return bone;
            }

            var hips = Add("Hips", root.transform, new Vector3(0f, 1f, 0f));
            var spine = Add("Spine", hips, new Vector3(0f, 1.1f, 0f));
            var chest = Add("Chest", spine, new Vector3(0f, 1.25f, 0f));
            var neck = Add("Neck", chest, new Vector3(0f, 1.5f, 0f));
            Add("Head", neck, new Vector3(0f, 1.6f, 0f));
            var arms = new Dictionary<string, Transform[]>();
            foreach (var side in new[] { "Left", "Right" })
            {
                var x = side == "Right" ? 1f : -1f;
                var thigh = Add(side + "UpperLeg", hips, new Vector3(x * 0.1f, 0.95f, 0f));
                var shin = Add(side + "LowerLeg", thigh, new Vector3(x * 0.1f, 0.5f, 0.01f));
                Add(side + "Foot", shin, new Vector3(x * 0.1f, 0.08f, 0f));
                var shoulder = Add(side + "Shoulder", chest, new Vector3(x * 0.05f, 1.42f, 0f));
                var upper = Add(side + "UpperArm", shoulder, new Vector3(x * 0.18f, 1.42f, 0f));
                var lower = Add(side + "LowerArm", upper, new Vector3(x * 0.46f, 1.42f, 0f));
                var hand = Add(side + "Hand", lower, new Vector3(x * 0.73f, 1.42f, 0f));
                var z = 0.03f;
                foreach (var finger in new[] { "Index", "Middle", "Little" })
                {
                    var proximal = Add(side + finger + "1", hand, new Vector3(x * 0.82f, 1.42f, z));
                    var middle = Add(side + finger + "2", proximal, new Vector3(x * 0.86f, 1.42f, z));
                    Add(side + finger + "3", middle, new Vector3(x * 0.89f, 1.42f, z));
                    z -= 0.03f;
                }

                arms[side] = new[] { chest, upper, lower, hand };
            }

            var avatar = Track(AvatarBuilder.BuildHumanAvatar(root, new HumanDescription
            {
                human = human.ToArray(),
                skeleton = skeleton.ToArray(),
                upperArmTwist = 0.5f,
                lowerArmTwist = 0.5f,
                upperLegTwist = 0.5f,
                lowerLegTwist = 0.5f,
                armStretch = 0.05f,
                legStretch = 0.05f,
            }));
            Assert.That(avatar.isValid && avatar.isHuman, Is.True, "the test body must be a valid human avatar");
            root.AddComponent<Animator>().avatar = avatar;

            var body = new GameObject("Body");
            body.transform.SetParent(root.transform, false);
            var renderer = body.AddComponent<SkinnedMeshRenderer>();
            renderer.bones = bones.ToArray();
            renderer.sharedMesh = Track(ArmStrips(bones, arms));
            renderer.sharedMaterials = new[] { Track(new Material(Shader.Find("Hidden/InternalErrorShader"))) };
            return root;
        }

        // 腕ごとに、胸・肩・肘・手首の 4 列を上下 2 点で結ぶ帯を張る。胸の列は体に残る側なので、最初の区間が切り口になる。
        private static Mesh ArmStrips(List<Transform> bones, Dictionary<string, Transform[]> arms)
        {
            var vertices = new List<Vector3>();
            var weights = new List<BoneWeight>();
            var triangles = new List<int>();
            foreach (var arm in arms)
            {
                var x = arm.Key == "Right" ? 1f : -1f;
                var columns = new[] { 0.05f, 0.18f, 0.46f, 0.73f };
                var start = vertices.Count;
                for (var c = 0; c < columns.Length; c++)
                {
                    var bone = bones.IndexOf(arm.Value[c]);
                    vertices.Add(new Vector3(x * columns[c], 1.45f, 0f));
                    vertices.Add(new Vector3(x * columns[c], 1.39f, 0f));
                    weights.Add(new BoneWeight { boneIndex0 = bone, weight0 = 1f });
                    weights.Add(new BoneWeight { boneIndex0 = bone, weight0 = 1f });
                }

                for (var c = 0; c < columns.Length - 1; c++)
                {
                    var a = start + (c * 2);
                    triangles.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
                }
            }

            var mesh = new Mesh { name = "Body" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(vertices.Select(_ => Vector3.back).ToList());
            mesh.SetTangents(vertices.Select(_ => new Vector4(1f, 0f, 0f, 1f)).ToList());
            mesh.SetUVs(0, vertices.Select(v => new Vector2(v.x, v.y)).ToList());
            mesh.SetTriangles(triangles, 0);
            mesh.boneWeights = weights.ToArray();
            mesh.bindposes = bones.Select(b => b.worldToLocalMatrix).ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static string HumanName(string bone)
        {
            foreach (var finger in new[] { "Index", "Middle", "Little" })
            {
                foreach (var side in new[] { "Left", "Right" })
                {
                    if (bone.StartsWith(side + finger, StringComparison.Ordinal))
                    {
                        var joint = bone[bone.Length - 1] == '1' ? "Proximal" : bone[bone.Length - 1] == '2' ? "Intermediate" : "Distal";
                        return side + " " + finger + " " + joint;
                    }
                }
            }

            return bone;
        }

        private static SkeletonBone Skeleton(Transform bone)
        {
            return new SkeletonBone { name = bone.name, position = bone.localPosition, rotation = bone.localRotation, scale = Vector3.one };
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}

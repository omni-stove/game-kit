using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Shooter.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Shooter.Editor
{
    // 腕の切り口は肩の側へ引き伸ばして、一人称のカメラから開いた端が見えないようにする。
    public static class FirstPersonArmsBuilder
    {
        public const string LogTag = "[FirstPersonArmsBuilder]";

        public const float DefaultSleeveExtension = 1.5f;

        public const string DefaultRightArmName = "RightArm";

        public const string DefaultLeftArmName = "LeftArm";

        public static GameObject Build(
            GameObject rig,
            string prefabPath,
            string meshFolder,
            string rightRendererName = DefaultRightArmName,
            string leftRendererName = DefaultLeftArmName,
            float sleeveExtension = DefaultSleeveExtension)
        {
            if (rig == null)
            {
                throw new ArgumentNullException(nameof(rig));
            }

            if (!(sleeveExtension >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(sleeveExtension), sleeveExtension, "sleeveExtension must not be negative");
            }

            SceneBuildHelpers.EnsureFolder(meshFolder);
            SceneBuildHelpers.EnsureFolder(Path.GetDirectoryName(prefabPath)?.Replace('\\', '/'));
            GameObject root = Object.Instantiate(rig);
            try
            {
                root.name = Path.GetFileNameWithoutExtension(prefabPath);
                Animator animator = root.GetComponent<Animator>();
                if (animator == null || !animator.isHuman)
                {
                    throw new InvalidOperationException($"{LogTag} '{rig.name}' has no humanoid Animator at its root");
                }

                animator.runtimeAnimatorController = null;

                // 腕がカメラの外にある間も、スクリプトが骨を動かす。
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                SkinnedMeshRenderer[] bodies = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (bodies.Length == 0)
                {
                    throw new InvalidOperationException($"{LogTag} '{rig.name}' has no skinned mesh to cut the arms from");
                }

                SkinnedMeshRenderer body = bodies.OrderByDescending(b => b.sharedMesh != null ? b.sharedMesh.vertexCount : 0).First();
                AddArm(root, body, animator.GetBoneTransform(HumanBodyBones.RightUpperArm), rightRendererName, true, meshFolder, sleeveExtension);
                AddArm(root, body, animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), leftRendererName, false, meshFolder, sleeveExtension);
                foreach (SkinnedMeshRenderer original in bodies)
                {
                    Object.DestroyImmediate(original.gameObject);
                }

                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void AddArm(
            GameObject root, SkinnedMeshRenderer body, Transform upperArm, string name, bool right, string meshFolder, float sleeveExtension)
        {
            var kept = new HashSet<int>(Enumerable.Range(0, body.bones.Length)
                .Where(i => body.bones[i] != null && body.bones[i].IsChildOf(upperArm)));
            Mesh mesh = Object.Instantiate(body.sharedMesh);
            mesh.name = name;

            BoneWeight[] weights = mesh.boneWeights;
            var inArm = new bool[weights.Length];
            for (int v = 0; v < weights.Length; v++)
            {
                inArm[v] = KeepArmWeights(ref weights[v], kept) >= 0.5f;
            }

            mesh.boneWeights = weights;

            HashSet<(Vector3, Vector3)> inner = InnerEdges(mesh);
            var materials = new List<Material>();
            var parts = new List<int[]>();
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                int[] all = mesh.GetTriangles(s);
                var part = new List<int>();
                for (int t = 0; t < all.Length; t += 3)
                {
                    if (inArm[all[t]] && inArm[all[t + 1]] && inArm[all[t + 2]])
                    {
                        part.AddRange(new[] { all[t], all[t + 1], all[t + 2] });
                    }
                }

                if (part.Count > 0)
                {
                    parts.Add(part.ToArray());
                    materials.Add(body.sharedMaterials[s]);
                }
            }

            if (parts.Count == 0)
            {
                throw new InvalidOperationException($"{LogTag} no triangles of '{body.name}' follow {upperArm.name}");
            }

            mesh.subMeshCount = parts.Count;
            for (int s = 0; s < parts.Count; s++)
            {
                mesh.SetTriangles(parts[s], s);
            }

            Extend(mesh, inner, SleeveOffset(body, upperArm, sleeveExtension), Array.IndexOf(body.bones, upperArm));

            // 体の残りの頂点はどの三角形も使わなくなったので、ここで落とす。
            MeshUtility.Optimize(mesh);
            mesh.OptimizeReorderVertexBuffer();

            var arm = new GameObject(name);
            arm.transform.SetParent(root.transform, false);
            var renderer = arm.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = SaveMesh(mesh, $"{meshFolder}/FirstPerson{name}.asset");
            renderer.bones = body.bones;
            renderer.rootBone = upperArm;
            renderer.sharedMaterials = materials.ToArray();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.updateWhenOffscreen = true;
            FirstPersonArmSide.Mark(arm, right);
        }

        private static Vector3 SleeveOffset(SkinnedMeshRenderer body, Transform upperArm, float sleeveExtension)
        {
            // 指の骨を子に持つ骨を肘とみなす。上腕のひねりの骨は子が少ない。
            int elbow = Enumerable.Range(0, body.bones.Length).First(i => body.bones[i] != null
                && body.bones[i] != upperArm && body.bones[i].IsChildOf(upperArm) && body.bones[i].GetComponentsInChildren<Transform>().Length > 5);
            Matrix4x4[] binds = body.sharedMesh.bindposes;
            Vector3 At(int bone) => binds[bone].inverse.MultiplyPoint3x4(Vector3.zero);
            return (At(Array.IndexOf(body.bones, upperArm)) - At(elbow)) * sleeveExtension;
        }

        private static HashSet<(Vector3, Vector3)> InnerEdges(Mesh mesh)
        {
            Vector3[] points = mesh.vertices;
            var seen = new HashSet<(Vector3, Vector3)>();
            foreach ((int a, int b) in Edges(mesh.triangles))
            {
                seen.Add((points[a], points[b]));
            }

            return new HashSet<(Vector3, Vector3)>(seen.Where(e => seen.Contains((e.Item2, e.Item1))));
        }

        private static void Extend(Mesh mesh, HashSet<(Vector3, Vector3)> inner, Vector3 offset, int bone)
        {
            Vector3[] points = mesh.vertices;
            var left = new HashSet<(Vector3, Vector3)>(Edges(mesh.triangles).Select(e => (points[e.A], points[e.B])));
            List<Vector3> vertices = points.ToList();
            List<Vector3> normals = mesh.normals.ToList();
            List<Vector4> tangents = mesh.tangents.ToList();
            List<Vector2> uvs = mesh.uv.ToList();
            List<BoneWeight> weights = mesh.boneWeights.ToList();
            // 頂点データが無いメッシュは空の配列が返るので、頂点数と同じ長さのものだけ伸ばす。
            bool hasNormals = normals.Count == points.Length;
            bool hasTangents = tangents.Count == points.Length;
            bool hasUvs = uvs.Count == points.Length;
            var drawn = new Dictionary<int, int>();
            int Drawn(int v)
            {
                if (!drawn.TryGetValue(v, out int copy))
                {
                    copy = vertices.Count;
                    drawn[v] = copy;
                    vertices.Add(vertices[v] + offset);
                    if (hasNormals)
                    {
                        normals.Add(normals[v]);
                    }

                    if (hasTangents)
                    {
                        tangents.Add(tangents[v]);
                    }

                    if (hasUvs)
                    {
                        uvs.Add(uvs[v]);
                    }

                    weights.Add(new BoneWeight { boneIndex0 = bone, weight0 = 1f });
                }

                return copy;
            }

            var parts = new List<List<int>>();
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                List<int> part = mesh.GetTriangles(s).ToList();
                foreach ((int a, int b) in Edges(part.ToArray()).ToArray())
                {
                    if (inner.Contains((points[a], points[b])) && !left.Contains((points[b], points[a])))
                    {
                        part.AddRange(new[] { b, a, Drawn(a), b, Drawn(a), Drawn(b) });
                    }
                }

                parts.Add(part);
            }

            mesh.SetVertices(vertices);
            if (hasNormals)
            {
                mesh.SetNormals(normals);
            }

            if (hasTangents)
            {
                mesh.SetTangents(tangents);
            }

            if (hasUvs)
            {
                mesh.SetUVs(0, uvs);
            }

            mesh.boneWeights = weights.ToArray();
            for (int s = 0; s < parts.Count; s++)
            {
                mesh.SetTriangles(parts[s], s);
            }
        }

        private static IEnumerable<(int A, int B)> Edges(int[] triangles)
        {
            for (int t = 0; t < triangles.Length; t += 3)
            {
                yield return (triangles[t], triangles[t + 1]);
                yield return (triangles[t + 1], triangles[t + 2]);
                yield return (triangles[t + 2], triangles[t]);
            }
        }

        private static float KeepArmWeights(ref BoneWeight w, HashSet<int> kept)
        {
            w.weight0 = kept.Contains(w.boneIndex0) ? w.weight0 : 0f;
            w.weight1 = kept.Contains(w.boneIndex1) ? w.weight1 : 0f;
            w.weight2 = kept.Contains(w.boneIndex2) ? w.weight2 : 0f;
            w.weight3 = kept.Contains(w.boneIndex3) ? w.weight3 : 0f;
            float share = w.weight0 + w.weight1 + w.weight2 + w.weight3;
            if (share <= 0f)
            {
                w = new BoneWeight { boneIndex0 = kept.First(), weight0 = 1f };
                return 0f;
            }

            w.weight0 /= share;
            w.weight1 /= share;
            w.weight2 /= share;
            w.weight3 /= share;
            return share;
        }

        private static Mesh SaveMesh(Mesh mesh, string path)
        {
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            string name = saved.name;
            EditorUtility.CopySerialized(mesh, saved);
            saved.name = name;
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(saved);
            return saved;
        }
    }
}

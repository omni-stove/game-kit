using System;
using System.Collections.Generic;
using System.IO;
using GameKit.Runtime;
using GameKit.World;
using UnityEngine;
using NumericsQuaternion = System.Numerics.Quaternion;
using NumericsVector3 = System.Numerics.Vector3;

namespace GameKit.Editor
{
    // シーンの当たりを、サーバーが Physics を使わずに引けるマップファイル (WorldMapFile) に写す。
    // どの当たりを書くか (include) と組の番号 (groupOf) はキットが渡し、渡さなければ有効な当たりをすべて書き、剛体の下を剛体ごとの組にする。
    public static class WorldMapExporter
    {
        public const string LogTag = "[MapCollision]";
        public const string FileExtension = WorldMapFile.Extension;

        public static WorldMap Collect(IReadOnlyList<GameObject> roots, List<Collider> sourcesById = null)
        {
            return Collect(roots, null, null, sourcesById);
        }

        public static WorldMap Collect(
            IReadOnlyList<GameObject> roots, Func<Collider, bool> include, Func<Collider, int> groupOf, List<Collider> sourcesById = null)
        {
            if (roots == null)
            {
                throw new ArgumentNullException(nameof(roots));
            }

            sourcesById?.Clear();
            if (groupOf == null)
            {
                groupOf = new RigidbodyColliderGroups(roots).GroupOf;
            }

            var colliders = new List<Collider>();
            foreach (var root in roots)
            {
                if (root != null)
                {
                    colliders.AddRange(root.GetComponentsInChildren<Collider>(true));
                }
            }

            var shapes = new List<WorldCollider>();
            var unsupported = new List<string>();
            foreach (var collider in colliders)
            {
                if (!IsExported(collider) || (include != null && !include(collider)))
                {
                    continue;
                }

                var id = shapes.Count;
                var shape = ToWorldCollider(collider, id, groupOf(collider));
                if (shape == null)
                {
                    if (!IsSupported(collider))
                    {
                        unsupported.Add(PathOf(collider.transform) + " (" + collider.GetType().Name + ")");
                    }

                    continue;
                }

                shapes.Add(shape);
                sourcesById?.Add(collider);
            }

            // 書き出さないと、サーバーでだけ通り抜けられる床や壁になる
            if (unsupported.Count > 0)
            {
                throw new InvalidOperationException(
                    LogTag + " these colliders cannot be exported (use Mesh/Box/Sphere/Capsule colliders): " + string.Join(", ", unsupported));
            }

            return new WorldMap(shapes);
        }

        // キャラクターの体と車輪は動くので、動かない物の当たりとしては書かない。
        public static bool IsExported(Collider collider)
        {
            return collider != null && collider.enabled && collider.gameObject.activeInHierarchy && !collider.isTrigger
                && !(collider is CharacterController) && !(collider is WheelCollider);
        }

        public static bool IsSupported(Collider collider)
        {
            return collider is MeshCollider || collider is BoxCollider || collider is SphereCollider || collider is CapsuleCollider;
        }

        // 形を持たない当たり (半径 0 の球、メッシュの無い MeshCollider) と、書けない種類の当たりは null を返す。
        public static WorldCollider ToWorldCollider(Collider collider, int id, int group)
        {
            if (collider == null)
            {
                throw new ArgumentNullException(nameof(collider));
            }

            var transform = collider.transform;
            var layer = collider.gameObject.layer;
            var scale = Abs(transform.lossyScale);
            switch (collider)
            {
                case BoxCollider box:
                    var half = Vector3.Scale(Abs(box.size), scale) * 0.5f;
                    return WorldCollider.Box(id, layer, group, transform.TransformPoint(box.center).ToNumerics(), half.ToNumerics(), NumericsQuaternion.Normalize(transform.rotation.ToNumerics()));
                case SphereCollider sphere:
                    var sphereRadius = Mathf.Abs(sphere.radius) * Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
                    if (!(sphereRadius > 0f))
                    {
                        return null;
                    }

                    return WorldCollider.Sphere(id, layer, group, transform.TransformPoint(sphere.center).ToNumerics(), sphereRadius);
                case CapsuleCollider capsule:
                    return ToCapsule(capsule, id, layer, group, scale);
                case MeshCollider meshCollider:
                    return ToMesh(meshCollider, id, layer, group);
                default:
                    return null;
            }
        }

        public static void WriteFile(string path, WorldMap map)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            // 書きかけのファイルをサーバーやテストが読まないよう、隣に書いてから置き換える
            var temporary = path + ".tmp";
            using (var stream = File.Create(temporary))
            {
                WorldMapFile.Write(stream, map);
            }

            Replace(temporary, path);
        }

        public static void WriteText(string path, string text)
        {
            // 書きかけのファイルをサーバーやテストが読まないよう、隣に書いてから置き換える
            var temporary = path + ".tmp";
            File.WriteAllText(temporary, text);
            Replace(temporary, path);
        }

        public static WorldMap ReadFile(string path)
        {
            using (var stream = File.OpenRead(path))
            {
                return WorldMapFile.Read(stream);
            }
        }

        public static string Describe(WorldMap map)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            var statics = 0;
            var pieces = 0;
            var bodies = 0;
            var doors = 0;
            foreach (var collider in map.Colliders)
            {
                if (MapColliderGroups.IsPiece(collider.Group))
                {
                    pieces++;
                }
                else if (MapColliderGroups.IsDoor(collider.Group))
                {
                    doors++;
                }
                else if (MapColliderGroups.IsBody(collider.Group))
                {
                    bodies++;
                }
                else
                {
                    statics++;
                }
            }

            return map.Colliders.Count + " colliders: " + statics + " static, " + pieces + " destructible pieces, " + bodies + " on rigidbodies, " + doors + " on door panels";
        }

        public static string PathOf(Transform transform)
        {
            if (transform == null)
            {
                throw new ArgumentNullException(nameof(transform));
            }

            var path = transform.name;
            for (var parent = transform.parent; parent != null; parent = parent.parent)
            {
                path = parent.name + "/" + path;
            }

            return path;
        }

        private static void Replace(string temporary, string path)
        {
            // Delete してから Move すると、その間に落ちたときや読まれたときに古いファイルも新しいファイルも無くなるので、置き換えは File.Replace に任せる。
            if (File.Exists(path))
            {
                File.Replace(temporary, path, null);
                return;
            }

            File.Move(temporary, path);
        }

        private static WorldCollider ToCapsule(CapsuleCollider capsule, int id, int layer, int group, Vector3 scale)
        {
            var axis = Mathf.Clamp(capsule.direction, 0, 2);
            var axisScale = scale[axis];
            var radiusScale = Mathf.Max(scale[(axis + 1) % 3], scale[(axis + 2) % 3]);
            var radius = Mathf.Abs(capsule.radius) * radiusScale;
            if (!(radius > 0f))
            {
                return null;
            }

            var halfSegment = Mathf.Max(0f, (Mathf.Abs(capsule.height) * axisScale * 0.5f) - radius);
            var localAxis = Vector3.zero;
            localAxis[axis] = 1f;
            var transform = capsule.transform;
            var center = transform.TransformPoint(capsule.center);
            var worldAxis = transform.rotation * localAxis;
            return WorldCollider.Capsule(
                id, layer, group, (center - (worldAxis * halfSegment)).ToNumerics(), (center + (worldAxis * halfSegment)).ToNumerics(), radius);
        }

        // convex の MeshCollider も元のメッシュの三角形のまま書き出す。凸なメッシュなら PhysX の凸包と同じ面になり、
        // 凸包を作り直すと PhysX の簡略化 (面の数の上限) と食い違うため
        private static WorldCollider ToMesh(MeshCollider meshCollider, int id, int layer, int group)
        {
            var mesh = meshCollider.sharedMesh;
            if (mesh == null)
            {
                return null;
            }

            var matrix = meshCollider.transform.localToWorldMatrix;
            var localVertices = mesh.vertices;
            var vertices = new NumericsVector3[localVertices.Length];
            for (var i = 0; i < localVertices.Length; i++)
            {
                vertices[i] = matrix.MultiplyPoint3x4(localVertices[i]).ToNumerics();
            }

            // 裏返しの拡大縮小では PhysX が面の向きを保つので、三角形の巡りを逆にして表を外へ向けたままにする
            var mirrored = matrix.determinant < 0f;
            var indices = new List<int>();
            for (var subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
            {
                if (mesh.GetTopology(subMesh) != MeshTopology.Triangles)
                {
                    continue;
                }

                var triangles = mesh.GetTriangles(subMesh);
                for (var i = 0; i + 2 < triangles.Length; i += 3)
                {
                    indices.Add(triangles[i]);
                    indices.Add(mirrored ? triangles[i + 2] : triangles[i + 1]);
                    indices.Add(mirrored ? triangles[i + 1] : triangles[i + 2]);
                }
            }

            return indices.Count == 0 ? null : WorldCollider.Mesh(id, layer, group, vertices, indices);
        }

        private static Vector3 Abs(Vector3 v)
        {
            return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        }
    }
}

using UnityEngine;
using UnityMesh = UnityEngine.Mesh;

namespace GameKit.Meshes.Tests
{
    internal static class MeshTestShapes
    {
        // 緯度と経度で区切った球。極の頂点も区切りの数だけ持つので、頂点は (rings + 1) * (segments + 1) 個。
        public static UnityMesh Sphere(int segments, int rings)
        {
            var vertices = new Vector3[(rings + 1) * (segments + 1)];
            for (var r = 0; r <= rings; r++)
            {
                var theta = Mathf.PI * r / rings;
                for (var s = 0; s <= segments; s++)
                {
                    var phi = 2f * Mathf.PI * s / segments;
                    vertices[(r * (segments + 1)) + s] = new Vector3(
                        Mathf.Sin(theta) * Mathf.Cos(phi),
                        Mathf.Cos(theta),
                        Mathf.Sin(theta) * Mathf.Sin(phi));
                }
            }

            var triangles = new int[rings * segments * 6];
            var t = 0;
            for (var r = 0; r < rings; r++)
            {
                for (var s = 0; s < segments; s++)
                {
                    var a = (r * (segments + 1)) + s;
                    var b = a + segments + 1;
                    triangles[t++] = a;
                    triangles[t++] = a + 1;
                    triangles[t++] = b;
                    triangles[t++] = a + 1;
                    triangles[t++] = b + 1;
                    triangles[t++] = b;
                }
            }

            var mesh = new UnityMesh { name = "TestSphere", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

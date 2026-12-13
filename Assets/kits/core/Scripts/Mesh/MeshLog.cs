using System.Globalization;

namespace GameKit.Meshes
{
    // GameKit.Mesh が Console に出す行。どれも [Mesh] で始め、grep で拾えるようにする。
    public static class MeshLog
    {
        public const string Tag = "[Mesh]";

        public static string LibraryMissing(string meshName, string failure)
        {
            return $"{Tag} '{meshName}' is kept as it is because meshopt is unavailable: {failure}";
        }

        public static string LibraryLoaded(string path, int version)
        {
            return $"{Tag} loaded meshopt {Format(version / 1000)}.{Format(version / 10 % 100)} from {path}";
        }

        public static string Level(string meshName, MeshLod lod, int sourceTriangles)
        {
            var percent = sourceTriangles == 0 ? 100f : 100f * lod.TriangleCount / sourceTriangles;
            return string.Format(
                CultureInfo.InvariantCulture,
                "{0} '{1}' LOD{2}: {3} triangles ({4:0.#}% of {5}, target {6:0.#}%), error {7:0.#####}",
                Tag,
                meshName,
                lod.Level,
                lod.TriangleCount,
                percent,
                sourceTriangles,
                lod.TargetRatio * 100f,
                lod.Error);
        }

        public static string Saved(string meshName, int levelCount, string path)
        {
            return $"{Tag} saved {levelCount} LODs of '{meshName}' to '{path}'";
        }

        public static string NonTriangleSubMesh(string meshName, int subMesh)
        {
            return $"{Tag} '{meshName}' sub-mesh {Format(subMesh)} is not triangles; it is kept as it is in every LOD";
        }

        public static string VertexFetchSkipped(string meshName, bool hasBlendShapes)
        {
            return hasBlendShapes
                ? $"{Tag} '{meshName}' has blend shapes, so its vertex order is kept (OptimizeVertexFetch is ignored)"
                : $"{Tag} '{meshName}' has a sub-mesh that is not triangles, so its vertex order is kept (OptimizeVertexFetch is ignored)";
        }

        private static string Format(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}

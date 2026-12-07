using System.Numerics;
using GameKit.World;

namespace Action3D.Core.Tests
{
    // テストで使うステージ。床の上面は y = 0 に置き、足元の高さがそのまま床からの高さになるようにする。
    internal static class Stages
    {
        public const float FallLimit = -20f;

        public static readonly Aabb3 Ground = new Aabb3(new Vector3(-50f, -1f, -50f), new Vector3(50f, 0f, 50f));

        // x が 0 より先には床が無い。崖の端から走り出るテストに使う。
        public static readonly Aabb3 Ledge = new Aabb3(new Vector3(-50f, -1f, -50f), new Vector3(0f, 0f, 50f));

        public static Stage Floor(params Aabb3[] more)
        {
            var blocks = new Aabb3[more.Length + 1];
            blocks[0] = Ground;
            more.CopyTo(blocks, 1);
            return new Stage(blocks, null, null, Vector3.Zero, FallLimit);
        }

        public static Stage Of(Aabb3[] blocks, MovingPlatform[] platforms = null, Checkpoint[] checkpoints = null)
        {
            return Of(blocks, Vector3.Zero, platforms, checkpoints);
        }

        public static Stage Of(Aabb3[] blocks, Vector3 start, MovingPlatform[] platforms = null, Checkpoint[] checkpoints = null)
        {
            return new Stage(blocks, platforms, checkpoints, start, FallLimit);
        }

        public static Aabb3 Box(float minX, float minY, float minZ, float maxX, float maxY, float maxZ)
        {
            return new Aabb3(new Vector3(minX, minY, minZ), new Vector3(maxX, maxY, maxZ));
        }
    }
}

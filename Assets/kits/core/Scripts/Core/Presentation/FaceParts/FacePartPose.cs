using System.Numerics;

namespace GameKit.Core
{
    public readonly struct FacePartPose
    {
        public FacePartPose(string id, Vector2 offset, int cell)
        {
            Id = id;
            Offset = offset;
            Cell = cell;
        }

        public string Id { get; }

        // 顔のテクスチャの UV の単位で、パーツの絵を動かす量。
        public Vector2 Offset { get; }

        public int Cell { get; }
    }
}

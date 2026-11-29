using System.Numerics;

namespace GameKit.Core
{
    // 向きは +Z を前、+Y を上とする (Unity の Transform と同じ取り方)。
    public readonly struct CutsceneAnchorPose
    {
        public CutsceneAnchorPose(Vector3 position, Quaternion rotation)
        {
            Position = position;
            Rotation = rotation;
        }

        public Vector3 Position { get; }

        public Quaternion Rotation { get; }
    }
}

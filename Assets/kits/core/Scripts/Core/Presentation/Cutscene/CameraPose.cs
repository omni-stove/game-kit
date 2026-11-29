using System.Numerics;

namespace GameKit.Core
{
    public readonly struct CameraPose
    {
        public CameraPose(Vector3 position, Quaternion rotation, float fov)
        {
            Position = position;
            Rotation = rotation;
            Fov = fov;
        }

        public Vector3 Position { get; }

        // +Z を前、+Y を上とする向き。
        public Quaternion Rotation { get; }

        // 縦の画角 (度)。
        public float Fov { get; }

        public Vector3 Forward => Vector3.Transform(Vector3.UnitZ, Rotation);

        public static CameraPose Lerp(CameraPose from, CameraPose to, float weight)
        {
            return new CameraPose(
                Vector3.Lerp(from.Position, to.Position, weight),
                Quaternion.Normalize(Quaternion.Slerp(from.Rotation, to.Rotation, weight)),
                from.Fov + ((to.Fov - from.Fov) * weight));
        }
    }
}

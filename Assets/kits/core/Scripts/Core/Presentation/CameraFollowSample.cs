using System.Numerics;

namespace GameKit.Core
{
    public readonly struct CameraFollowSample
    {
        public static readonly CameraFollowSample Zero = new CameraFollowSample(Vector3.Zero, Vector3.Zero, Vector3.Zero, Vector3.Zero);

        public CameraFollowSample(Vector3 focus, Vector3 goal, Vector3 lookahead, Vector3 velocity)
        {
            Focus = focus;
            Goal = goal;
            Lookahead = lookahead;
            Velocity = velocity;
        }

        public Vector3 Focus { get; }

        public Vector3 Goal { get; }

        public Vector3 Lookahead { get; }

        public Vector3 Velocity { get; }
    }
}

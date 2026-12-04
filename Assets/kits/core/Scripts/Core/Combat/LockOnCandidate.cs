using System.Numerics;

namespace GameKit.Core
{
    public readonly struct LockOnCandidate
    {
        public LockOnCandidate(int id, Vector3 point, ILockOnLure lure = null)
        {
            Id = id;
            Point = point;
            Lure = lure;
        }

        public int Id { get; }

        public Vector3 Point { get; }

        // 囮を出せない相手は null。
        public ILockOnLure Lure { get; }
    }
}

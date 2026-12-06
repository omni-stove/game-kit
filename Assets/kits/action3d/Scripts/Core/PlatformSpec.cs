using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Numerics;

namespace Action3D.Core
{
    // 動く足場の定義。足場は動いた量を持つので、ステージに入るたびに Create で新しく作り、内容の定義を遊びの間に書き換えない。
    public sealed class PlatformSpec
    {
        public PlatformSpec(string id, Vector3 size, IReadOnlyList<Vector3> path, float speed)
        {
            // 足場と同じ検査で断るため、一度作ってみる。
            var probe = new MovingPlatform(id, size, path, speed);
            Id = probe.Id;
            Size = size;
            Speed = speed;
            Path = new ReadOnlyCollection<Vector3>(new List<Vector3>(path));
        }

        public string Id { get; }

        public Vector3 Size { get; }

        public IReadOnlyList<Vector3> Path { get; }

        public float Speed { get; }

        public MovingPlatform Create()
        {
            return new MovingPlatform(Id, Size, Path, Speed);
        }
    }
}

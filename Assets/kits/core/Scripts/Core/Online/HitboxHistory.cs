using System;
using System.Numerics;
using GameKit.World;

namespace GameKit.Core
{
    // 傾きを量と向きの角度ではなく目の横のずれ (LeanStep.EyeOffset) を世界の向きで持つのは、
    // 向きの角度を補間すると -π と π の境で逆に回るが、ずれのベクトルなら位置と同じく線形に補間できるため。
    public sealed class HitboxHistory
    {
        // 60Hz で約 1 秒分を持てる大きさにしてある。
        public const int DefaultCapacity = 64;

        private readonly TickHistory<Pose> _history;

        public HitboxHistory(int capacity = DefaultCapacity)
        {
            _history = new TickHistory<Pose>(capacity, SameTickRule.Overwrite, Pose.Lerp);
        }

        public int Capacity => _history.Capacity;

        public int Count => _history.Count;

        public void Record(int tick, Vector3 position)
        {
            Record(tick, position, Vector3.Zero);
        }

        public void Record(int tick, Vector3 position, Vector3 lean)
        {
            if (!WorldGeometry.IsFinite(lean))
            {
                throw new ArgumentOutOfRangeException(nameof(lean), lean, "lean must be finite");
            }

            _history.Record(tick, new Pose(position, lean));
        }

        public bool TrySample(double tick, out Vector3 position)
        {
            return TrySample(tick, out position, out _);
        }

        public bool TrySample(double tick, out Vector3 position, out Vector3 lean)
        {
            var found = _history.TrySample(tick, out var pose);
            position = pose.Position;
            lean = pose.Lean;
            return found;
        }

        public bool TryGetRange(out int oldestTick, out int newestTick)
        {
            return _history.TryGetRange(out oldestTick, out newestTick);
        }

        private readonly struct Pose
        {
            public Pose(Vector3 position, Vector3 lean)
            {
                Position = position;
                Lean = lean;
            }

            public Vector3 Position { get; }

            public Vector3 Lean { get; }

            public static Pose Lerp(Pose before, Pose after, float t)
            {
                return new Pose(Vector3.Lerp(before.Position, after.Position, t), Vector3.Lerp(before.Lean, after.Lean, t));
            }
        }
    }
}

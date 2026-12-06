using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace Arena.Core.Net
{
    // 入った側が画面に出す試合の様子。届いた 2 つのスナップショットの間を補間して作る。
    // 位置と向きだけを補間し、体力・ダウン・弾けたかは、表示の時刻が新しい方に届くまで古い方の値を出す。
    public sealed class MatchView
    {
        private readonly List<RobotPose> _robots = new List<RobotPose>(ArenaSnapshot.MaxRobots);
        private readonly List<ShotPose> _shots = new List<ShotPose>();

        public bool HasPose => _robots.Count > 0;

        public IReadOnlyList<RobotPose> Robots => _robots;

        public IReadOnlyList<ShotPose> Shots => _shots;

        public GameModeState State { get; private set; }

        public Side? Winner { get; private set; }

        public float RemainingSeconds { get; private set; }

        public bool TryGetRobot(int robotId, out RobotPose pose)
        {
            for (var i = 0; i < _robots.Count; i++)
            {
                if (_robots[i].Id == robotId)
                {
                    pose = _robots[i];
                    return true;
                }
            }

            pose = default;
            return false;
        }

        // t は from から to までの割合 (0〜1)。to の弾で from に無いものは、まだ出ていないので出さない。
        public void Blend(ArenaSnapshot from, ArenaSnapshot to, float t)
        {
            if (from == null)
            {
                throw new ArgumentNullException(nameof(from));
            }

            to ??= from;
            t = float.IsNaN(t) ? 0f : Math.Max(0f, Math.Min(1f, t));
            var reached = t >= 1f;
            var discrete = reached ? to : from;
            State = discrete.State;
            Winner = discrete.Winner;
            RemainingSeconds = Lerp(from.RemainingSeconds, to.RemainingSeconds, t);

            _robots.Clear();
            var robots = reached ? to.Robots : from.Robots;
            for (var i = 0; i < robots.Count; i++)
            {
                var row = robots[i];
                var position = row.Position;
                var facing = row.Facing;
                if (!reached)
                {
                    var at = to.Robots.IndexOf(row.Id);
                    if (at >= 0)
                    {
                        var next = to.Robots[at];
                        position = Vector3.Lerp(row.Position, next.Position, t);
                        facing = Turn(row.Facing, next.Facing, t);
                    }
                }

                _robots.Add(new RobotPose(row.Id, position, facing, row.Health, row.MaxHealth, row.DownValue, row.DownState));
            }

            _shots.Clear();
            var shots = reached ? to.Shots : from.Shots;
            for (var i = 0; i < shots.Count; i++)
            {
                var row = shots[i];
                var position = row.Position;
                var direction = row.Direction;
                if (!reached)
                {
                    var at = to.Shots.IndexOf(row.Id);
                    if (at >= 0)
                    {
                        var next = to.Shots[at];
                        position = Vector3.Lerp(row.Position, next.Position, t);
                        direction = Turn(row.Direction, next.Direction, t);
                    }
                }

                _shots.Add(new ShotPose(row.Id, row.OwnerId, position, direction, row.Radius, row.IsBurst));
            }
        }

        public void Clear()
        {
            _robots.Clear();
            _shots.Clear();
            State = GameModeState.Waiting;
            Winner = null;
            RemainingSeconds = 0f;
        }

        private static float Lerp(float a, float b, float t)
        {
            return a + ((b - a) * t);
        }

        // 長さ 1 の向きを線形に混ぜて伸ばし直す。真逆で長さが消えるときは新しい方を使う。
        private static Vector3 Turn(Vector3 from, Vector3 to, float t)
        {
            var mixed = Vector3.Lerp(from, to, t);
            var length = mixed.Length();
            return length > 1e-5f ? mixed / length : to;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace Arena.Core
{
    // 1 機分の動き・体力・ロックオンを InputFrame から進める。相手の機体の思考も同じ InputFrame で動かすので、プレイヤーかどうかで分けない。
    public sealed class Robot
    {
        public Robot(int id, RobotStats stats, Spec spec, IWorldCollision world, Vector3 position, Vector3 facing, CapsuleMoverSpec mover = null)
        {
            Stats = stats ?? throw new ArgumentNullException(nameof(stats));
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            Sheet = stats.ToSheet(spec.Mover);
            Motion = new AerialMover(id, Sheet, spec.Mover, world, position, facing, mover);

            // Sheet の float を通さず整数のまま渡すのは、大きな体力が float の桁に丸められないようにするため。
            Health = new Health(stats.MaxHealth);
        }

        public int Id => Motion.Id;

        // 組んだパーツの能力と撃ち方。動きは Sheet から読む。
        public RobotStats Stats { get; }

        // Motion が刻みごとに読む能力。
        public StatSheet Sheet { get; }

        public Spec Spec { get; }

        public AerialMover Motion { get; }

        public CapsuleMover Mover => Motion.Mover;

        public Health Health { get; }

        public LockOnAcquisition LockOn => Motion.LockOn;

        public float DownResistance => Sheet.Value(RobotStats.DownResistanceStat);

        public Vector3 Position => Motion.Position;

        // 相手がこの機体を狙う点。足元では低い段の陰に隠れるので、当たりの中心にする。
        public Vector3 AimPoint => Motion.AimPoint;

        public bool IsGrounded => Motion.IsGrounded;

        public Vector3 Facing => Motion.Facing;

        public Vector3 Velocity => Motion.Velocity;

        public int JumpsLeft => Motion.JumpsLeft;

        public int AirDashesLeft => Motion.AirDashesLeft;

        public float AirDashSecondsLeft => Motion.AirDashSecondsLeft;

        public bool IsAirDashing => Motion.IsAirDashing;

        public Vector3 AirDashDirection => Motion.AirDashDirection;

        public float LandingLagSecondsLeft => Motion.LandingLagSecondsLeft;

        public bool IsInLandingLag => Motion.IsInLandingLag;

        public int? TargetId => Motion.TargetId;

        public LockOnCandidate AsCandidate()
        {
            return Motion.AsCandidate();
        }

        // 倒れた機体も止めずに落とすのは、空中で倒れた機体が宙に浮いたまま残らないようにするため。
        public void Step(InputFrame input, float deltaSeconds, IReadOnlyList<LockOnCandidate> candidates)
        {
            if (Health.IsDead)
            {
                input = InputFrame.None;
            }

            Motion.Step(input.Move, input.Jump, input.Dash, deltaSeconds, candidates);
        }
    }
}

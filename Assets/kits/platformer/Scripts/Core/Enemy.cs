using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace Platformer.Core
{
    // 部屋に置かれた敵 1 体。部屋に入るたびに Game が作り直す。
    public sealed class Enemy
    {
        internal Enemy(int index, EnemySpec spec, Vector2 feet)
        {
            Index = index;
            Spec = spec;
            Spawn = feet;
            Body = new Body(Aabb2.FromFeet(feet, spec.Width, spec.Height));
            Health = new Health(spec.MaxHealth);
        }

        public int Index { get; }

        public EnemySpec Spec { get; }

        public Vector2 Spawn { get; }

        public Body Body { get; }

        public Health Health { get; }

        public BehaviorTree Brain { get; internal set; }

        public bool IsDead => Health.IsDead;

        public int Facing { get; internal set; } = -1;

        public float Speed { get; private set; }

        public bool Patrolling { get; private set; }

        public float ShotCooldown { get; internal set; }

        public bool ShotReady => ShotCooldown <= 0f && Spec.ShotDamage > 0;

        internal void Walk(int direction, float speed, bool patrolling)
        {
            if (direction != 0)
            {
                Facing = direction > 0 ? 1 : -1;
            }

            Speed = direction == 0 || !(speed > 0f) || float.IsInfinity(speed) ? 0f : speed;
            Patrolling = patrolling;
        }

        internal void Halt()
        {
            Speed = 0f;
            Patrolling = false;
        }
    }
}

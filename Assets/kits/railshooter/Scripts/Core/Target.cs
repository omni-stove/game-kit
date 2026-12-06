using System;
using System.Numerics;

namespace RailShooter.Core
{
    // 撃てる敵の当たりの球。動かし方はゲームが決め、MoveTo で位置を渡す。
    public sealed class Target
    {
        internal Target(int id, Vector3 position, float radius, int health)
        {
            if (!(radius >= 0f) || float.IsInfinity(radius))
            {
                throw new ArgumentOutOfRangeException(nameof(radius), radius, "radius must be a non-negative finite number");
            }

            if (health < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(health), health, "health must be at least 1");
            }

            Id = id;
            Position = position;
            Radius = radius;
            Health = health;
        }

        public int Id { get; }

        public Vector3 Position { get; private set; }

        public float Radius { get; }

        public int Health { get; private set; }

        public bool IsAlive => Health > 0;

        public bool IsMarked { get; internal set; }

        public void MoveTo(Vector3 position)
        {
            Position = position;
        }

        internal void Damage(int amount)
        {
            Health = Math.Max(0, Health - amount);
        }
    }
}

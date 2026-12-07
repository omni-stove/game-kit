using System;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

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

            Id = id;
            Position = position;
            Radius = radius;
            Health = new Health(health);
        }

        public int Id { get; }

        public Vector3 Position { get; private set; }

        public float Radius { get; }

        public Health Health { get; }

        public bool IsAlive => !Health.IsDead;

        public bool IsMarked { get; internal set; }

        // 半径を 0 より大きく寄せるのは、半径 0 の的を BodyCapsule が断るため。寄せた分は当たりの距離の 2 乗で消える。
        internal BodyCapsule Body => new BodyCapsule(Id, Position, Position, Math.Max(Radius, float.Epsilon));

        public void MoveTo(Vector3 position)
        {
            Position = position;
        }
    }
}

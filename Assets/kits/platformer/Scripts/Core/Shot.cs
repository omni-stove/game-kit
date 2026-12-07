using System.Numerics;
using GameKit.World;

namespace Platformer.Core
{
    // 敵が撃った弾。重力を受けず、まっすぐ進み、壁か自機に当たるか、決まった長さを進むと消える。
    public sealed class Shot
    {
        internal Shot(EnemySpec from, Vector2 center, Vector2 velocity)
        {
            From = from;
            Center = center;
            Velocity = velocity;
            Remaining = from.ShotRange;
        }

        // 撃った敵の種類。被弾をログに出すときと、ゲームが見た目を引くときに使う。
        public EnemySpec From { get; }

        public Vector2 Center { get; internal set; }

        public Vector2 Velocity { get; }

        // 消えるまでに進める残りの長さ。
        public float Remaining { get; internal set; }

        public Aabb2 Box => new Aabb2(Center.X - (From.ShotSize / 2f), Center.Y - (From.ShotSize / 2f), From.ShotSize, From.ShotSize);
    }
}

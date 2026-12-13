using System;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace TopDown.Core
{
    public enum Pose
    {
        Idle,
        Walk,
        Attack,
        Hurt,
        Dead,
    }

    // 画面で見た向き。上は画面の奥。
    public enum Heading
    {
        Down,
        Up,
        Left,
        Right,
    }

    // 自機と敵の姿と向きを、コマ送りの表 (FlipbookStateMap) の状態キーに直す。
    public static class Poses
    {
        public const string IdleKey = "idle";
        public const string WalkKey = "walk";
        public const string AttackKey = "attack";
        public const string HurtKey = "hurt";
        public const string DeadKey = "dead";

        public const string DownKey = "down";
        public const string UpKey = "up";
        public const string LeftKey = "left";
        public const string RightKey = "right";

        // 向きを付けた状態キーは "walk.left" のように書く。
        public const char Separator = '.';

        // 重なったときは、やられ・被弾・攻撃・歩き・止まるの順に勝つ。
        public static Pose Of(bool dead, bool hurt, bool attacking, bool moving)
        {
            return dead ? Pose.Dead
                : hurt ? Pose.Hurt
                : attacking ? Pose.Attack
                : moving ? Pose.Walk
                : Pose.Idle;
        }

        public static Pose Of(Player player)
        {
            if (player == null)
            {
                throw new ArgumentNullException(nameof(player));
            }

            return Of(player.Health.IsDead, player.IsHurt, player.IsAttacking, player.IsMoving);
        }

        public static Pose Of(Enemy enemy)
        {
            if (enemy == null)
            {
                throw new ArgumentNullException(nameof(enemy));
            }

            return Of(enemy.IsDead, enemy.IsHurt, enemy.IsAttacking, enemy.IsMoving);
        }

        public static string Key(Pose pose)
        {
            switch (pose)
            {
                case Pose.Idle:
                    return IdleKey;
                case Pose.Walk:
                    return WalkKey;
                case Pose.Attack:
                    return AttackKey;
                case Pose.Hurt:
                    return HurtKey;
                case Pose.Dead:
                    return DeadKey;
                default:
                    throw new ArgumentOutOfRangeException(nameof(pose), pose, "unknown pose");
            }
        }

        public static string Key(Heading heading)
        {
            switch (heading)
            {
                case Heading.Down:
                    return DownKey;
                case Heading.Up:
                    return UpKey;
                case Heading.Left:
                    return LeftKey;
                case Heading.Right:
                    return RightKey;
                default:
                    throw new ArgumentOutOfRangeException(nameof(heading), heading, "unknown heading");
            }
        }

        public static string StateKey(Pose pose, Heading heading)
        {
            return Key(pose) + Separator + Key(heading);
        }

        // カメラは見る相手から cameraOffset だけ離れて相手を見るので、その逆の水平の向きが画面の上になる。
        public static Vector3 ScreenUp(Vector3 cameraOffset)
        {
            return new Vector3(-cameraOffset.X, 0f, -cameraOffset.Z);
        }

        // screenUp が真上から見下ろして水平の向きを持たないときは、世界の +z を画面の上とする。
        // 斜めちょうどは上下に寄せる。左右を向く絵の無い表でも、上下の絵で歩いて見えるようにするため。
        public static Heading HeadingOf(Vector3 facing, Vector3 screenUp)
        {
            if (!WorldGeometry.TryHorizontalDirection(screenUp, out var up))
            {
                up = new Vector3(0f, 0f, 1f);
            }

            if (!WorldGeometry.TryHorizontalDirection(facing, out var forward))
            {
                return Heading.Down;
            }

            var right = new Vector3(up.Z, 0f, -up.X);
            var along = Vector3.Dot(forward, up);
            var across = Vector3.Dot(forward, right);
            if (Math.Abs(across) > Math.Abs(along))
            {
                return across > 0f ? Heading.Right : Heading.Left;
            }

            return along >= 0f ? Heading.Up : Heading.Down;
        }

        // 向きを付けた状態キー、姿だけの状態キー、表の FallbackClipId の順に引く。空なら今のクリップのままにさせる。
        public static string ClipFor(FlipbookStateMap map, Pose pose, Heading heading)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            if (map.TryGet(StateKey(pose, heading), out var clipId) || map.TryGet(Key(pose), out clipId))
            {
                return clipId;
            }

            return map.FallbackClipId;
        }
    }
}

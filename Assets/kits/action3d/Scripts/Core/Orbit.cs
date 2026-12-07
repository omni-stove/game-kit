using System;
using System.Numerics;
using GameKit.World;

namespace Action3D.Core
{
    // 自機の周りを回る三人称のカメラの向きと、壁に当たったときに寄せた距離。
    // Unity の当たり (Physics) で調べないのは、当たりの正本を Game の Stage の箱の 1 か所にしているため。
    public sealed class Orbit
    {
        public Orbit(OrbitSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Pitch = spec.StartPitch;
        }

        public OrbitSpec Spec { get; }

        // カメラの水平の向き。InputFrame.CameraYaw と同じく、上から見て +Z から時計回りの度で、-180 より大きく 180 以下に収める。
        public float Yaw { get; private set; }

        // 上下の角度。正で上から見下ろす。
        public float Pitch { get; private set; }

        // カメラの前の水平の向き (Y は 0)。
        public Vector3 Forward => Player.Direction(Yaw);

        // 焦点からカメラへの長さ 1 の向き。
        public Vector3 Back
        {
            get
            {
                var radians = Pitch * (Math.PI / 180.0);
                var cos = (float)Math.Cos(radians);
                var sin = (float)Math.Sin(radians);
                return (-Forward * cos) + new Vector3(0f, sin, 0f);
            }
        }

        // 向きを yaw に、上下を始めの角度に戻す。ステージに入ったときに、自機の向きの後ろから見るのに使う。
        public void Reset(float yaw)
        {
            Yaw = float.IsNaN(yaw) || float.IsInfinity(yaw) ? 0f : Normalize(yaw);
            Pitch = Spec.StartPitch;
        }

        // stick は倒した量 (-1..1) で秒を掛けて回し、mouse はフレームの間に動いた量でそのまま回す。どちらも X が右、Y が上。
        public void Turn(Vector2 stick, Vector2 mouse, float deltaSeconds)
        {
            if (!Finite(stick))
            {
                stick = Vector2.Zero;
            }

            if (!Finite(mouse))
            {
                mouse = Vector2.Zero;
            }

            var dt = deltaSeconds > 0f && !float.IsInfinity(deltaSeconds) ? deltaSeconds : 0f;
            var turn = (stick * (Spec.StickDegreesPerSecond * dt)) + (mouse * Spec.PointerDegreesPerUnit);

            // 上へ倒すと見上げる。見上げるにはカメラを下げる (見下ろす角度を減らす)。
            var pitchSign = Spec.InvertPitch ? 1f : -1f;
            Yaw = Normalize(Yaw + turn.X);
            Pitch = Math.Max(Spec.MinPitch, Math.Min(Spec.MaxPitch, Pitch + (pitchSign * turn.Y)));
        }

        public Vector3 Focus(Vector3 feet)
        {
            return feet + new Vector3(0f, Spec.FocusHeight, 0f);
        }

        // 焦点からカメラまでの距離。焦点とカメラの間に箱があれば、当たった面から WallMargin だけ手前に寄せる。
        public float Reach(Vector3 focus, Stage stage)
        {
            if (stage == null)
            {
                throw new ArgumentNullException(nameof(stage));
            }

            var back = Back;
            var nearest = Spec.Distance + Spec.WallMargin;
            foreach (var block in stage.Blocks)
            {
                nearest = Nearer(focus, back, nearest, block);
            }

            foreach (var platform in stage.Platforms)
            {
                nearest = Nearer(focus, back, nearest, platform.Box);
            }

            return Math.Max(Spec.MinDistance, Math.Min(Spec.Distance, nearest - Spec.WallMargin));
        }

        // 焦点からカメラを置く位置までのずれ。
        public Vector3 Offset(Vector3 focus, Stage stage)
        {
            return Back * Reach(focus, stage);
        }

        // origin から direction (長さ 1) へ進んで box の面に入るまでの長さ。当たらなければ false。origin が box の中なら当たりにしない。
        public static bool Cast(Vector3 origin, Vector3 direction, Aabb3 box, out float distance)
        {
            distance = 0f;
            var enter = float.NegativeInfinity;
            var exit = float.PositiveInfinity;
            for (var axis = 0; axis < 3; axis++)
            {
                var o = Component(origin, axis);
                var d = Component(direction, axis);
                var min = Component(box.Min, axis);
                var max = Component(box.Max, axis);
                if (Math.Abs(d) < 1e-8f)
                {
                    if (o <= min || o >= max)
                    {
                        return false;
                    }

                    continue;
                }

                var t1 = (min - o) / d;
                var t2 = (max - o) / d;
                enter = Math.Max(enter, Math.Min(t1, t2));
                exit = Math.Min(exit, Math.Max(t1, t2));
            }

            // 焦点が箱の中にあるとき (閉じた扉に頭が触れているときなど) に寄せきると、カメラが自機に重なって何も見えなくなる。
            if (enter < 0f || enter >= exit)
            {
                return false;
            }

            distance = enter;
            return true;
        }

        private static float Nearer(Vector3 focus, Vector3 back, float nearest, Aabb3 box)
        {
            return Cast(focus, back, box, out var hit) && hit < nearest ? hit : nearest;
        }

        private static float Component(Vector3 v, int axis)
        {
            return axis == 0 ? v.X : axis == 1 ? v.Y : v.Z;
        }

        private static bool Finite(Vector2 v)
        {
            return !(float.IsNaN(v.X) || float.IsInfinity(v.X) || float.IsNaN(v.Y) || float.IsInfinity(v.Y));
        }

        private static float Normalize(float degrees)
        {
            var wrapped = degrees % 360f;
            if (wrapped > 180f)
            {
                wrapped -= 360f;
            }
            else if (wrapped <= -180f)
            {
                wrapped += 360f;
            }

            return wrapped;
        }
    }
}

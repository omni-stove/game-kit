using System;
using System.Numerics;

namespace RailShooter.Core
{
    // 自機を後ろから道筋の向きに沿って追うカメラの位置と向き。傾きは自機の横の速さに、決まった遅れでついて行く。
    public sealed class Chase
    {
        private readonly ViewSpec _view;
        private readonly Spec _spec;
        private Vector2 _lastOffset;

        public Chase(ViewSpec view, Spec spec)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        // 度。自機が右へ動くと正になり、右が下がる向きに傾く。
        public float TiltDegrees { get; private set; }

        // 遅れを持ち越さずに今の自機に合わせる。始めたときとやり直したときに、前のゲームの傾きを残さないため。
        public void Snap(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            _lastOffset = game.Ship.Offset;
            TiltDegrees = 0f;
        }

        public void Step(Game game, float seconds)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (!(seconds > 0f) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "seconds must be positive and finite");
            }

            var offset = game.Ship.Offset;
            var side = (offset.X - _lastOffset.X) / seconds / _spec.MoveSpeed;
            _lastOffset = offset;
            var target = Math.Min(Math.Max(side, -1f), 1f) * _view.CameraTiltDegrees;
            if (_view.CameraTiltSeconds <= 0f)
            {
                TiltDegrees = target;
                return;
            }

            // 歩の長さによらず同じ遅れになるよう、1 歩で縮める割合を指数で決める。
            var blend = 1f - (float)Math.Exp(-seconds / _view.CameraTiltSeconds);
            TiltDegrees += (target - TiltDegrees) * blend;
        }

        public RailPose Pose(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var pose = game.Pose;
            var follow = game.Ship.Offset * _view.CameraFollow;
            var position = pose.ToWorld(follow, -_view.CameraDistance) + (pose.Up * _view.CameraHeight);
            var toFocus = pose.ToWorld(follow, _view.CameraLookAhead) - position;
            var forward = toFocus.LengthSquared() > 0f ? Vector3.Normalize(toFocus) : pose.Forward;

            var radians = TiltDegrees * (float)(Math.PI / 180.0);
            var tilted = (pose.Up * (float)Math.Cos(radians)) + (pose.Right * (float)Math.Sin(radians));
            var right = Vector3.Cross(tilted, forward);
            right = right.LengthSquared() > 0f ? Vector3.Normalize(right) : pose.Right;
            var up = Vector3.Cross(forward, right);
            return new RailPose(position, forward, up, right);
        }
    }
}

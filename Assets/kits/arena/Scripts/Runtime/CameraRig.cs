using System;
using Arena.Core;
using Arena.Core.Net;
using GameKit.Runtime;
using UnityEngine;

namespace Arena.Runtime
{
    // 手元の機体と、その機体が相手にする敵 (Game.FocusOf) を core の PairFraming で画面に収める。tuning の cameraDistance と cameraHeight を最も近い置き場所とし、
    // 2 機の足元と頭が画面の端から cameraFitMargin の内側に入りきらなければ引く。ここでは Game と届いた様子から 2 機とステージの広さを引く。
    public static class CameraRig
    {
        public const float DefaultAspect = PairFraming.DefaultAspect;

        public static Pose Frame(Game game, int robotId, float verticalFovDegrees, float aspect)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var own = game.RobotOf(robotId);
            var other = game.FocusOf(robotId);
            return Frame(game, own.Position, own.Facing, other.Position, verticalFovDegrees, aspect);
        }

        // 対戦に入った側の Game は進まないので、機体の位置は届いた様子 (view) から、ステージと tuning は game から引く。
        public static Pose Frame(Game game, MatchView view, int robotId, float verticalFovDegrees, float aspect)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (view == null)
            {
                throw new ArgumentNullException(nameof(view));
            }

            if (!view.TryGetRobot(robotId, out var own) || !TryNearestEnemy(game, view, robotId, own, out var other))
            {
                return Frame(game, robotId, verticalFovDegrees, aspect);
            }

            return Frame(game, own.Position, own.Facing, other.Position, verticalFovDegrees, aspect);
        }

        // 届いた様子はロックを持たないので、いちばん近い生きている敵、皆倒れていればいちばん近い敵を収める。陣営は game から引く。
        private static bool TryNearestEnemy(Game game, MatchView view, int robotId, RobotPose own, out RobotPose other)
        {
            other = default;
            var side = game.SideOf(robotId);
            var found = false;
            var foundAlive = false;
            var best = float.MaxValue;
            foreach (var pose in view.Robots)
            {
                if (pose.Id < 0 || pose.Id >= game.Robots.Count || game.SideOf(pose.Id) == side)
                {
                    continue;
                }

                var alive = !pose.IsDead;
                var distance = System.Numerics.Vector3.DistanceSquared(pose.Position, own.Position);
                if ((alive && !foundAlive) || (alive == foundAlive && distance < best))
                {
                    best = distance;
                    other = pose;
                    found = true;
                    foundAlive = alive;
                }
            }

            return found;
        }

        public static void Follow(Camera camera, Game game, MatchView view, int robotId)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            PairFraming.Apply(camera, Frame(game, view, robotId, camera.fieldOfView, camera.aspect));
        }

        public static void Follow(Camera camera, Game game, int robotId)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            PairFraming.Apply(camera, Frame(game, robotId, camera.fieldOfView, camera.aspect));
        }

        private static Pose Frame(
            Game game, System.Numerics.Vector3 own, System.Numerics.Vector3 ownFacing, System.Numerics.Vector3 other, float verticalFovDegrees, float aspect)
        {
            var spec = game.Content.Spec;
            return PairFraming.Frame(
                own.ToUnity(),
                ownFacing.ToUnity(),
                other.ToUnity(),
                spec.RobotHeight,
                spec.CameraDistance,
                spec.CameraHeight,
                spec.CameraFitMargin,
                verticalFovDegrees,
                aspect,
                game.Stage.Spec.Width * 0.5f,
                game.Stage.Spec.Depth * 0.5f);
        }
    }
}

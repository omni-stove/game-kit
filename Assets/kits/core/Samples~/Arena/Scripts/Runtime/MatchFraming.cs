using System;
using GameKit.Samples.Arena.Core;
using GameKit.Samples.Arena.Core.Net;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;
using NumericsVector3 = System.Numerics.Vector3;

namespace GameKit.Samples.Arena.Runtime
{
    // 手元の機体と、その機体が相手にする敵 (ロックしている敵、いなければいちばん近い敵) を core の CameraRig の引きで収める。
    // 引きの値は tuning の cameraDistance・cameraHeight・cameraFitMargin と機体の高さから作り、ステージの広さの内側にカメラを留める。
    public static class MatchFraming
    {
        public const float DefaultAspect = CameraFramingModel.DefaultAspect;

        public static CameraFramingSpec SpecOf(Spec tuning)
        {
            if (tuning == null)
            {
                throw new ArgumentNullException(nameof(tuning));
            }

            return new CameraFramingSpec(tuning.CameraDistance, tuning.CameraHeight, tuning.CameraFitMargin, targetHeight: tuning.RobotHeight);
        }

        // 足元の点で返す。対戦に入った側の Game は進まないので、view があれば機体の位置は届いた様子から引き、無いか機体が届いていなければ game から引く。
        // 収める敵がいなければ false で、own と ownFacing だけが入る。
        public static bool TryGetSubjects(
            Game game, MatchView view, int robotId, out NumericsVector3 own, out NumericsVector3 ownFacing, out NumericsVector3 other)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (view != null && view.TryGetRobot(robotId, out var pose))
            {
                own = pose.Position;
                ownFacing = pose.Facing;
                if (TryNearestEnemy(game, view, robotId, pose, out var enemy))
                {
                    other = enemy.Position;
                    return true;
                }
            }

            var robot = game.RobotOf(robotId);
            own = robot.Position;
            ownFacing = robot.Facing;
            var focus = game.FocusOf(robotId);
            other = focus != null ? focus.Position : own;
            return focus != null;
        }

        // シーンを組むときにカメラを置く場所。Play では CameraRig が毎フレーム同じ引きで置き直す。
        public static Pose Frame(Game game, int robotId, float verticalFovDegrees, float aspect)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var hasOther = TryGetSubjects(game, null, robotId, out var own, out var facing, out var other);
            var targets = hasOther ? new[] { other } : Array.Empty<NumericsVector3>();
            var stage = game.Stage.Spec;
            var pose = new CameraFramingModel(SpecOf(game.Content.Spec))
                .Frame(own, facing, targets, verticalFovDegrees, aspect, stage.Width * 0.5f, stage.Depth * 0.5f);
            return new Pose(pose.Position.ToUnity(), pose.Rotation.ToUnity());
        }

        // game の試合を rig に収めさせる。view と robotId は毎フレーム読むので、対戦が切れて届いた様子を残す側に替わっても、同じ試合のうちは呼び直さなくてよい。
        public static void Follow(CameraRig rig, Game game, Func<MatchView> view, Func<int> robotId)
        {
            if (rig == null)
            {
                throw new ArgumentNullException(nameof(rig));
            }

            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (view == null)
            {
                throw new ArgumentNullException(nameof(view));
            }

            if (robotId == null)
            {
                throw new ArgumentNullException(nameof(robotId));
            }

            var one = new NumericsVector3[1];
            var stage = game.Stage.Spec;
            rig.UseFraming(SpecOf(game.Content.Spec));
            rig.FollowGroup(
                () =>
                {
                    TryGetSubjects(game, view(), robotId(), out var own, out _, out _);
                    return own;
                },
                () =>
                {
                    if (!TryGetSubjects(game, view(), robotId(), out _, out _, out var other))
                    {
                        return Array.Empty<NumericsVector3>();
                    }

                    one[0] = other;
                    return one;
                },
                () =>
                {
                    TryGetSubjects(game, view(), robotId(), out _, out var facing, out _);
                    return facing;
                },
                stage.Width * 0.5f,
                stage.Depth * 0.5f);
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
                var distance = NumericsVector3.DistanceSquared(pose.Position, own.Position);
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
    }
}

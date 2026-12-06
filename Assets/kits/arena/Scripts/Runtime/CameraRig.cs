using System;
using Arena.Core;
using Arena.Core.Net;
using UnityEngine;

namespace Arena.Runtime
{
    // 手元の機体の後ろ、相手と結んだ線の延長に置き、2 機の間を見る。tuning の cameraDistance と cameraHeight を最も近い置き場所とし、
    // 2 機の足元と頭が画面の端から cameraFitMargin の内側に入りきらなければ、同じ見下ろしの角度のまま引く。
    // core の GameKit.Runtime.CameraRig を使わないのは、あちらが 1 つの点を追う作りで、2 機を収めるための引きを持たないため。
    public static class CameraRig
    {
        // 1 段ごとに cameraDistance と cameraHeight へ掛ける倍率の増え幅と、引く段の上限。
        public const float PullStep = 0.25f;
        public const int MaxPullSteps = 64;

        public const float DefaultAspect = 16f / 9f;

        private const float _minDirectionLength = 1e-4f;

        // own は手元の機体、other は相手の足元。ownFacing は 2 機が重なって後ろが決まらないときに使う。
        public static Pose Frame(
            Vector3 own,
            Vector3 ownFacing,
            Vector3 other,
            float robotHeight,
            float distance,
            float height,
            float fitMargin,
            float verticalFovDegrees,
            float aspect,
            float areaHalfWidth = float.PositiveInfinity,
            float areaHalfDepth = float.PositiveInfinity)
        {
            if (!(distance > 0f) || float.IsInfinity(distance))
            {
                throw new ArgumentOutOfRangeException(nameof(distance), distance, "distance must be a finite value above 0");
            }

            if (!(height >= 0f) || float.IsInfinity(height))
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, "height must be a finite value of 0 or more");
            }

            if (!(fitMargin > 0f && fitMargin <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(fitMargin), fitMargin, "the fit margin must be above 0 and at most 1");
            }

            if (!(verticalFovDegrees > 0f && verticalFovDegrees < 180f))
            {
                throw new ArgumentOutOfRangeException(nameof(verticalFovDegrees), verticalFovDegrees, "the field of view must be between 0 and 180 degrees");
            }

            if (!(aspect > 0f) || float.IsInfinity(aspect))
            {
                aspect = DefaultAspect;
            }

            var back = Flat(own - other);
            if (back.sqrMagnitude == 0f)
            {
                back = -Flat(ownFacing);
            }

            if (back.sqrMagnitude == 0f)
            {
                back = Vector3.back;
            }

            var up = Vector3.up * robotHeight;
            var focus = (own + other + up) * 0.5f;
            var tanY = Mathf.Tan(verticalFovDegrees * 0.5f * Mathf.Deg2Rad) * fitMargin;
            var tanX = tanY * aspect;

            var pose = default(Pose);
            for (var step = 0; step <= MaxPullSteps; step++)
            {
                var scale = 1f + (step * PullStep);
                var position = own + (back * (distance * scale)) + (Vector3.up * (height * scale));

                // 壁の外に出ると壁の外側の面が 2 機を隠すので、床の内側に押し戻す。足りない分は引く段が高さで補う。
                position.x = Mathf.Clamp(position.x, -areaHalfWidth, areaHalfWidth);
                position.z = Mathf.Clamp(position.z, -areaHalfDepth, areaHalfDepth);
                var look = focus - position;
                var rotation = look.sqrMagnitude > 0f ? Quaternion.LookRotation(look, Vector3.up) : Quaternion.LookRotation(-back, Vector3.up);
                pose = new Pose(position, rotation);
                if (Sees(pose, own, tanX, tanY) && Sees(pose, own + up, tanX, tanY)
                    && Sees(pose, other, tanX, tanY) && Sees(pose, other + up, tanX, tanY))
                {
                    return pose;
                }
            }

            return pose;
        }

        public static Pose Frame(Game game, int robotId, float verticalFovDegrees, float aspect)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var own = robotId == Game.FirstId ? game.First : robotId == Game.SecondId ? game.Second
                : throw new ArgumentOutOfRangeException(nameof(robotId), robotId, "no robot with this id");
            var other = own == game.First ? game.Second : game.First;
            var spec = game.Content.Spec;
            return Frame(
                ArenaStage.ToUnity(own.Position),
                ArenaStage.ToUnity(own.Facing),
                ArenaStage.ToUnity(other.Position),
                spec.RobotHeight,
                spec.CameraDistance,
                spec.CameraHeight,
                spec.CameraFitMargin,
                verticalFovDegrees,
                aspect,
                game.Stage.Spec.Width * 0.5f,
                game.Stage.Spec.Depth * 0.5f);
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

            var otherId = Game.OpponentIdOf(robotId);
            if (!view.TryGetRobot(robotId, out var own) || !view.TryGetRobot(otherId, out var other))
            {
                return Frame(game, robotId, verticalFovDegrees, aspect);
            }

            var spec = game.Content.Spec;
            return Frame(
                ArenaStage.ToUnity(own.Position),
                ArenaStage.ToUnity(own.Facing),
                ArenaStage.ToUnity(other.Position),
                spec.RobotHeight,
                spec.CameraDistance,
                spec.CameraHeight,
                spec.CameraFitMargin,
                verticalFovDegrees,
                aspect,
                game.Stage.Spec.Width * 0.5f,
                game.Stage.Spec.Depth * 0.5f);
        }

        public static void Follow(Camera camera, Game game, MatchView view, int robotId)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            var pose = Frame(game, view, robotId, camera.fieldOfView, camera.aspect);
            camera.transform.SetPositionAndRotation(pose.position, pose.rotation);
        }

        public static void Follow(Camera camera, Game game, int robotId)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            var pose = Frame(game, robotId, camera.fieldOfView, camera.aspect);
            camera.transform.SetPositionAndRotation(pose.position, pose.rotation);
        }

        // 点がカメラの前にあり、上下左右とも見える角度の内側にあるか。
        public static bool Sees(Pose pose, Vector3 point, float tanX, float tanY)
        {
            var local = Quaternion.Inverse(pose.rotation) * (point - pose.position);
            return local.z > 0f && Mathf.Abs(local.x) <= local.z * tanX && Mathf.Abs(local.y) <= local.z * tanY;
        }

        private static Vector3 Flat(Vector3 v)
        {
            var flat = new Vector3(v.x, 0f, v.z);
            return flat.magnitude > _minDirectionLength ? flat.normalized : Vector3.zero;
        }
    }
}

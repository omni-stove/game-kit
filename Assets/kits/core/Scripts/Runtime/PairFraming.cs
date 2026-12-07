using System;
using UnityEngine;

namespace GameKit.Runtime
{
    // 手元の体の後ろ、相手と結んだ線の延長にカメラを置き、2 つの体の間を見る。distance と height を最も近い置き場所とし、
    // 2 つの足元と頭が画面の端から fitMargin の内側に入りきらなければ、同じ見下ろしの角度のまま引く。
    // CameraRig を使わないのは、あちらが 1 つの点を追う作りで、2 つを収めるための引きを持たないため。
    public static class PairFraming
    {
        // 1 段ごとに distance と height へ掛ける倍率の増え幅と、引く段の上限。
        public const float PullStep = 0.25f;
        public const int MaxPullSteps = 64;

        public const float DefaultAspect = 16f / 9f;

        // own は手元の体、other は相手の足元。ownFacing は 2 つが重なって後ろが決まらないときに使う。
        // areaHalfWidth・areaHalfDepth は原点を真ん中にした床の半分の広さで、カメラをその内側に留める。
        public static Pose Frame(
            Vector3 own,
            Vector3 ownFacing,
            Vector3 other,
            float bodyHeight,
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

            var back = Heading(own - other);
            if (back.sqrMagnitude == 0f)
            {
                back = -Heading(ownFacing);
            }

            if (back.sqrMagnitude == 0f)
            {
                back = Vector3.back;
            }

            var up = Vector3.up * bodyHeight;
            var focus = (own + other + up) * 0.5f;
            var tanY = Mathf.Tan(verticalFovDegrees * 0.5f * Mathf.Deg2Rad) * fitMargin;
            var tanX = tanY * aspect;

            var pose = default(Pose);
            for (var step = 0; step <= MaxPullSteps; step++)
            {
                var scale = 1f + (step * PullStep);
                var position = own + (back * (distance * scale)) + (Vector3.up * (height * scale));

                // 壁の外に出ると壁の外側の面が 2 つを隠すので、床の内側に押し戻す。足りない分は引く段が高さで補う。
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

        public static void Apply(Camera camera, Pose pose)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            camera.transform.SetPositionAndRotation(pose.position, pose.rotation);
        }

        // 点がカメラの前にあり、上下左右とも見える角度の内側にあるか。
        public static bool Sees(Pose pose, Vector3 point, float tanX, float tanY)
        {
            var local = Quaternion.Inverse(pose.rotation) * (point - pose.position);
            return local.z > 0f && Mathf.Abs(local.x) <= local.z * tanX && Mathf.Abs(local.y) <= local.z * tanY;
        }

        // 向きを決められないときに 0 を返すのは、呼ぶ側が次の候補 (体の向き・既定の後ろ) へ順に回せるようにするため。
        private static Vector3 Heading(Vector3 offset)
        {
            return GameKit.World.WorldGeometry.TryHorizontalDirection(offset.ToNumerics(), out var direction) ? direction.ToUnity() : Vector3.zero;
        }
    }
}

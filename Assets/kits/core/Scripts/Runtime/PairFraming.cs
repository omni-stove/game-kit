using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 手元の体と相手の 2 つを CameraFramingModel で画面に収め、Unity の Pose で返す。引き方の計算はあちらが持つ。
    public static class PairFraming
    {
        public const float PullStep = CameraFramingSpec.DefaultPullStep;
        public const int MaxPullSteps = CameraFramingSpec.DefaultMaxPullSteps;

        public const float DefaultAspect = CameraFramingModel.DefaultAspect;

        // 毎フレーム呼ばれるので、同じ値のうちは spec と model と対象の一覧を作り直さない。Unity の主スレッドからだけ呼ぶ前提。
        private static readonly System.Numerics.Vector3[] _other = new System.Numerics.Vector3[1];
        private static CameraFramingModel _model;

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
            var model = Model(distance, height, fitMargin, bodyHeight);
            _other[0] = other.ToNumerics();
            var pose = model.Frame(own.ToNumerics(), ownFacing.ToNumerics(), _other, verticalFovDegrees, aspect, areaHalfWidth, areaHalfDepth);
            return new Pose(pose.Position.ToUnity(), pose.Rotation.ToUnity());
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
            return CameraFramingModel.Sees(
                new CameraPose(pose.position.ToNumerics(), pose.rotation.ToNumerics(), 0f), point.ToNumerics(), tanX, tanY);
        }

        private static CameraFramingModel Model(float distance, float height, float fitMargin, float bodyHeight)
        {
            var spec = _model?.Spec;
            if (spec != null && spec.Distance == distance && spec.Height == height && spec.FitMargin == fitMargin && spec.TargetHeight == bodyHeight)
            {
                return _model;
            }

            _model = new CameraFramingModel(new CameraFramingSpec(distance, height, fitMargin, targetHeight: bodyHeight));
            return _model;
        }
    }
}

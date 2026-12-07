using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // カットを流す前のカメラの姿勢を覚えて戻す。JSON のカット (CutscenePlayer) と Timeline のカット (CameraShotMixer) で戻し方をそろえる。
    // 戻すのはローカルの位置と向きにする。親が動くカメラ (乗り物や人に付けたもの) を、流した後に親に付いたままの位置へ戻すため。
    public readonly struct SavedCameraPose
    {
        private SavedCameraPose(Vector3 localPosition, Quaternion localRotation, CameraPose pose)
        {
            LocalPosition = localPosition;
            LocalRotation = localRotation;
            Pose = pose;
            IsSaved = true;
        }

        public Vector3 LocalPosition { get; }

        public Quaternion LocalRotation { get; }

        // 覚えたときのワールドの姿勢と画角。カットの頭や間で元の姿勢から移るときに混ぜる。
        public CameraPose Pose { get; }

        public bool IsSaved { get; }

        public static SavedCameraPose Save(Camera camera)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            var t = camera.transform;
            return new SavedCameraPose(t.localPosition, t.localRotation, Read(camera));
        }

        public static CameraPose Read(Camera camera)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            var t = camera.transform;
            var position = t.position;
            var rotation = t.rotation;
            return new CameraPose(
                new System.Numerics.Vector3(position.x, position.y, position.z),
                new System.Numerics.Quaternion(rotation.x, rotation.y, rotation.z, rotation.w),
                camera.fieldOfView);
        }

        public static void Write(Camera camera, CameraPose pose)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            camera.transform.SetPositionAndRotation(
                new Vector3(pose.Position.X, pose.Position.Y, pose.Position.Z),
                new Quaternion(pose.Rotation.X, pose.Rotation.Y, pose.Rotation.Z, pose.Rotation.W));
            camera.fieldOfView = pose.Fov;
        }

        public void Restore(Camera camera)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            if (!IsSaved)
            {
                throw new InvalidOperationException("no camera pose was saved");
            }

            var t = camera.transform;
            t.localPosition = LocalPosition;
            t.localRotation = LocalRotation;
            camera.fieldOfView = Pose.Fov;
        }
    }
}

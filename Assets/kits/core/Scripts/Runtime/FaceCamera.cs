using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 置いた物を毎フレームカメラの方へ向ける。向きの計算は CameraFacingRotation に任せ、ここでは結果を当てるだけにする。
    public sealed class FaceCamera : MonoBehaviour
    {
        [SerializeField]
        private CameraFacing _facing = CameraFacing.YAxis;

        // 空なら Camera.main を使う。
        [SerializeField]
        private Camera _camera;

        public CameraFacing Facing
        {
            get => _facing;
            set => _facing = value;
        }

        public Camera Camera
        {
            get => _camera;
            set => _camera = value;
        }

        // 動く物とカメラがその回の位置と向きを決め終えてから向けるよう、Update ではなく LateUpdate で回す。
        private void LateUpdate()
        {
            Apply();
        }

        // 向けるカメラが無いフレームは今の向きのまま残す。
        public void Apply()
        {
            if (_facing == CameraFacing.None)
            {
                return;
            }

            var target = _camera != null ? _camera : Camera.main;
            if (target == null)
            {
                return;
            }

            var current = transform.rotation;
            transform.rotation = CameraFacingRotation.Rotation(_facing, target.transform.rotation.ToNumerics(), current.ToNumerics()).ToUnity();
        }
    }
}

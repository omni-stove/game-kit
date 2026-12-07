using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    // ゲームが ICameraBorrowRig を渡さないときに DeathCamView が使う代役。止める部品は持たず、子のカメラを借り、壁は CameraWallCheck で止める。
    public sealed class StandInCameraRig : ICameraBorrowRig
    {
        public static readonly Vector3 DefaultShoulderOffset = new Vector3(0.5f, 0.2f, -2.5f);

        public const float DefaultPointerDegreesPerUnit = 0.1f;

        public const float DefaultStickDegreesPerSecond = 120f;

        private readonly Component _owner;
        private Camera _camera;

        public StandInCameraRig(Component owner)
        {
            _owner = owner != null ? owner : throw new ArgumentNullException(nameof(owner));
        }

        public Camera Camera => _camera != null ? _camera : (_camera = FindChildCamera(_owner.transform));

        public float MaxPitch { get; set; } = GameKit.Core.LookAngles.DefaultMaxPitch;

        public Vector3 ShoulderOffset { get; set; } = DefaultShoulderOffset;

        public float CollisionRadius { get; set; } = CameraWallCheck.DefaultRadius;

        public LayerMask CollisionMask { get; set; } = Physics.DefaultRaycastLayers;

        public float PointerDegreesPerUnit { get; set; } = DefaultPointerDegreesPerUnit;

        public float StickDegreesPerSecond { get; set; } = DefaultStickDegreesPerSecond;

        // 目の部品を持たないので、借りる前のカメラの位置を目とみなす。
        public Vector3 EyePosition => Camera != null ? Camera.transform.position : _owner.transform.position;

        public static Camera FindChildCamera(Transform body)
        {
            if (body == null)
            {
                throw new ArgumentNullException(nameof(body));
            }

            foreach (var camera in body.GetComponentsInChildren<Camera>(true))
            {
                if (camera.transform != body)
                {
                    return camera;
                }
            }

            return null;
        }

        public void Suspend(bool keepFirstPerson)
        {
        }

        public void Resume(bool reenableView)
        {
        }

        public Vector3 ResolveBoomPosition(Vector3 origin, Vector3 offset, Transform ignoreRoot)
        {
            return CameraWallCheck.ResolveBoomPosition(origin, offset, _owner.transform, ignoreRoot, CollisionRadius, CollisionMask);
        }

        public Vector3 ResolveFreeMove(Vector3 from, Vector3 delta)
        {
            return CameraWallCheck.ResolveFreeMove(from, delta, _owner.transform, CollisionRadius, CollisionMask);
        }

        public Vector2 ReadLookDegrees(InputAction action, float deltaSeconds)
        {
            if (action == null)
            {
                return Vector2.zero;
            }

            var raw = action.ReadValue<Vector2>();
            if (raw == Vector2.zero)
            {
                return Vector2.zero;
            }

            // マウスやタッチの delta はフレームあたりの移動量なので deltaTime を掛けない。スティックは速度として扱う。
            return action.activeControl?.device is Pointer
                ? raw * PointerDegreesPerUnit
                : raw * (StickDegreesPerSecond * Mathf.Max(0f, deltaSeconds));
        }
    }
}

using System;

namespace GameKit.Core
{
    // 乗る位置・降りる位置・座る位置はシーンの置き方なので、ここではなく座席の部品が持つ。
    public sealed class VehicleSeatSpec
    {
        public const VehicleSeatPose DefaultPose = VehicleSeatPose.Seated;

        public const VehicleCameraView DefaultCameraView = VehicleCameraView.Chase;

        public const float DefaultOwnWeaponArcDegrees = 0f;

        public const float MaxOwnWeaponArcDegrees = 360f;

        public const float DefaultOwnWeaponSpreadMultiplier = 1.5f;

        public const float DefaultOwnWeaponArcCenterDegrees = 0f;

        public VehicleSeatSpec(
            VehicleSeatRole role,
            VehicleSeatPose pose = DefaultPose,
            VehicleCameraView cameraView = DefaultCameraView,
            float ownWeaponArcDegrees = DefaultOwnWeaponArcDegrees,
            float ownWeaponSpreadMultiplier = DefaultOwnWeaponSpreadMultiplier,
            float ownWeaponArcCenterDegrees = DefaultOwnWeaponArcCenterDegrees)
        {
            if (!Enum.IsDefined(typeof(VehicleSeatRole), role))
            {
                throw new ArgumentOutOfRangeException(nameof(role), role, "role is not a defined VehicleSeatRole");
            }

            if (!Enum.IsDefined(typeof(VehicleSeatPose), pose))
            {
                throw new ArgumentOutOfRangeException(nameof(pose), pose, "pose is not a defined VehicleSeatPose");
            }

            if (!Enum.IsDefined(typeof(VehicleCameraView), cameraView))
            {
                throw new ArgumentOutOfRangeException(nameof(cameraView), cameraView, "cameraView is not a defined VehicleCameraView");
            }

            if (!(ownWeaponArcDegrees >= 0f && ownWeaponArcDegrees <= MaxOwnWeaponArcDegrees))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(ownWeaponArcDegrees), ownWeaponArcDegrees, "ownWeaponArcDegrees must be between 0 and 360");
            }

            if (!(ownWeaponSpreadMultiplier >= 1f) || float.IsInfinity(ownWeaponSpreadMultiplier))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(ownWeaponSpreadMultiplier), ownWeaponSpreadMultiplier, "ownWeaponSpreadMultiplier must be at least 1 and finite");
            }

            if (float.IsNaN(ownWeaponArcCenterDegrees) || float.IsInfinity(ownWeaponArcCenterDegrees))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(ownWeaponArcCenterDegrees), ownWeaponArcCenterDegrees, "ownWeaponArcCenterDegrees must be finite");
            }

            Role = role;
            Pose = pose;
            CameraView = cameraView;
            OwnWeaponArcDegrees = ownWeaponArcDegrees;
            OwnWeaponSpreadMultiplier = ownWeaponSpreadMultiplier;
            OwnWeaponArcCenterDegrees = ownWeaponArcCenterDegrees;
        }

        public VehicleSeatRole Role { get; }

        public VehicleSeatPose Pose { get; }

        public VehicleCameraView CameraView { get; }

        public float OwnWeaponArcDegrees { get; }

        public float OwnWeaponSpreadMultiplier { get; }

        // 座席の前 (0) から右回りに測った、撃てる範囲の真ん中の向き (度)。後ろの席が前の人の背を避けて横と後ろを撃てるようにするため。
        public float OwnWeaponArcCenterDegrees { get; }

        // 運転席は撃つ手が空かないので、範囲を持っていても自分の武器では撃たない。乗り物に付いた武器を運転席に付けるかはジャンルの kit が決める。
        public bool CanFireOwnWeapon => Role != VehicleSeatRole.Driver && OwnWeaponArcDegrees > 0f;

        public bool AllowsOwnWeaponAt(float yawOffsetDegrees)
        {
            if (float.IsNaN(yawOffsetDegrees) || float.IsInfinity(yawOffsetDegrees))
            {
                throw new ArgumentOutOfRangeException(nameof(yawOffsetDegrees), yawOffsetDegrees, "yawOffsetDegrees must be finite");
            }

            if (!CanFireOwnWeapon)
            {
                return false;
            }

            return OwnWeaponArcDegrees >= MaxOwnWeaponArcDegrees
                || Math.Abs(DeltaDegrees(OwnWeaponArcCenterDegrees, yawOffsetDegrees)) <= OwnWeaponArcDegrees * 0.5f;
        }

        public bool CrouchesRider => Pose != VehicleSeatPose.Standing;

        private static float DeltaDegrees(float fromDegrees, float toDegrees)
        {
            var delta = (toDegrees - fromDegrees) % 360f;
            if (delta > 180f)
            {
                delta -= 360f;
            }
            else if (delta <= -180f)
            {
                delta += 360f;
            }

            return delta;
        }
    }
}

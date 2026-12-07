using System;

namespace GameKit.Core
{
    // 地図を見下ろすカメラ (RTS・街づくりなど) の速さと範囲。長さは地図のマスの幅を 1 とし、画面の長さはピクセルで書く。
    public sealed class OverheadCameraSpec
    {
        public const float DefaultPanSpeed = 14f;
        public const float DefaultEdgePanPixels = 8f;
        public const float DefaultRotateSpeed = 90f;
        public const float DefaultZoomStep = 2f;
        public const float DefaultMinDistance = 8f;
        public const float DefaultMaxDistance = 36f;
        public const float DefaultStartDistance = 18f;
        public const float DefaultPitch = 55f;
        public const float DefaultBoundsMargin = 2f;

        public OverheadCameraSpec(
            float panSpeed = DefaultPanSpeed,
            float edgePanPixels = DefaultEdgePanPixels,
            float rotateSpeed = DefaultRotateSpeed,
            float zoomStep = DefaultZoomStep,
            float minDistance = DefaultMinDistance,
            float maxDistance = DefaultMaxDistance,
            float startDistance = DefaultStartDistance,
            float pitch = DefaultPitch,
            float boundsMargin = DefaultBoundsMargin)
        {
            PanSpeed = SpecGuard.NonNegativeFinite(panSpeed, nameof(panSpeed));
            EdgePanPixels = SpecGuard.NonNegativeFinite(edgePanPixels, nameof(edgePanPixels));
            RotateSpeed = SpecGuard.NonNegativeFinite(rotateSpeed, nameof(rotateSpeed));
            ZoomStep = SpecGuard.NonNegativeFinite(zoomStep, nameof(zoomStep));
            MinDistance = SpecGuard.PositiveFinite(minDistance, nameof(minDistance));
            MaxDistance = SpecGuard.PositiveFinite(maxDistance, nameof(maxDistance));
            if (MaxDistance < MinDistance)
            {
                throw new ArgumentOutOfRangeException(nameof(maxDistance), maxDistance, nameof(maxDistance) + " must not be less than " + nameof(minDistance));
            }

            StartDistance = SpecGuard.PositiveFinite(startDistance, nameof(startDistance));
            if (StartDistance < MinDistance || StartDistance > MaxDistance)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(startDistance), startDistance, nameof(startDistance) + " must be between " + nameof(minDistance) + " and " + nameof(maxDistance));
            }

            Pitch = SpecGuard.PositiveAngle(pitch, nameof(pitch));
            BoundsMargin = SpecGuard.NonNegativeFinite(boundsMargin, nameof(boundsMargin));
        }

        public static OverheadCameraSpec Default { get; } = new OverheadCameraSpec();

        // キーで動かすときの、1 秒に進むマスの数。画面の端に触れたときも同じ速さで動く。
        public float PanSpeed { get; }

        // カーソルが画面の端からこのピクセルの内に入ると、その向きへ動く。0 なら端では動かない。
        public float EdgePanPixels { get; }

        // 1 秒に回る角度。
        public float RotateSpeed { get; }

        // ホイールの 1 目盛りで近づく・離れるマスの数。
        public float ZoomStep { get; }

        public float MinDistance { get; }

        public float MaxDistance { get; }

        public float StartDistance { get; }

        // 見下ろす角度 (地面からの度)。
        public float Pitch { get; }

        // 見ている点が地図の外へ出られるマスの数。
        public float BoundsMargin { get; }
    }
}

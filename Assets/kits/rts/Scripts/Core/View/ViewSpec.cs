using GameKit.Core;

namespace Rts.Core
{
    // マウスで遊ぶ画面の調整値 (カメラの速さと範囲、選択の判定、ミニマップの大きさ)。長さはマスの幅を 1 とし、画面の長さはピクセルで書く。
    public sealed class ViewSpec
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
        public const float DefaultDragPixels = 6f;
        public const float DefaultDoubleClickSeconds = 0.3f;
        public const float DefaultPickRadius = 0.4f;
        public const float DefaultMinimapSize = 0.28f;
        public const float DefaultMinimapMargin = 12f;

        public ViewSpec(
            float panSpeed = DefaultPanSpeed,
            float edgePanPixels = DefaultEdgePanPixels,
            float rotateSpeed = DefaultRotateSpeed,
            float zoomStep = DefaultZoomStep,
            float minDistance = DefaultMinDistance,
            float maxDistance = DefaultMaxDistance,
            float startDistance = DefaultStartDistance,
            float pitch = DefaultPitch,
            float boundsMargin = DefaultBoundsMargin,
            float dragPixels = DefaultDragPixels,
            float doubleClickSeconds = DefaultDoubleClickSeconds,
            float pickRadius = DefaultPickRadius,
            float minimapSize = DefaultMinimapSize,
            float minimapMargin = DefaultMinimapMargin)
        {
            PanSpeed = SpecGuard.NonNegativeFinite(panSpeed, nameof(panSpeed));
            EdgePanPixels = SpecGuard.NonNegativeFinite(edgePanPixels, nameof(edgePanPixels));
            RotateSpeed = SpecGuard.NonNegativeFinite(rotateSpeed, nameof(rotateSpeed));
            ZoomStep = SpecGuard.NonNegativeFinite(zoomStep, nameof(zoomStep));
            MinDistance = SpecGuard.PositiveFinite(minDistance, nameof(minDistance));
            MaxDistance = SpecGuard.PositiveFinite(maxDistance, nameof(maxDistance));
            if (MaxDistance < MinDistance)
            {
                throw new System.ArgumentOutOfRangeException(nameof(maxDistance), maxDistance, nameof(maxDistance) + " must not be less than " + nameof(minDistance));
            }

            StartDistance = SpecGuard.PositiveFinite(startDistance, nameof(startDistance));
            if (StartDistance < MinDistance || StartDistance > MaxDistance)
            {
                throw new System.ArgumentOutOfRangeException(
                    nameof(startDistance), startDistance, nameof(startDistance) + " must be between " + nameof(minDistance) + " and " + nameof(maxDistance));
            }

            Pitch = SpecGuard.PositiveAngle(pitch, nameof(pitch));
            BoundsMargin = SpecGuard.NonNegativeFinite(boundsMargin, nameof(boundsMargin));
            DragPixels = SpecGuard.NonNegativeFinite(dragPixels, nameof(dragPixels));
            DoubleClickSeconds = SpecGuard.NonNegativeFinite(doubleClickSeconds, nameof(doubleClickSeconds));
            PickRadius = SpecGuard.NonNegativeFinite(pickRadius, nameof(pickRadius));
            MinimapSize = SpecGuard.Fraction(minimapSize, nameof(minimapSize));
            MinimapMargin = SpecGuard.NonNegativeFinite(minimapMargin, nameof(minimapMargin));
        }

        public static ViewSpec Default { get; } = new ViewSpec();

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

        // 見ている点がマップの外へ出られるマスの数。
        public float BoundsMargin { get; }

        // 押してからこのピクセルより動かすと、クリックでなく枠で囲む選択にする。
        public float DragPixels { get; }

        // 同じユニットをこの秒の内に 2 度クリックすると、画面に見えている同じ種類を全部選ぶ。
        public float DoubleClickSeconds { get; }

        // クリックした場所から、ユニットの体の縁までこのマスの内なら、そのユニットを指したとみなす。
        public float PickRadius { get; }

        // ミニマップの一辺の、画面の高さに対する割合。0 なら出さない。
        public float MinimapSize { get; }

        // ミニマップを画面の左下の角から離すピクセル。
        public float MinimapMargin { get; }
    }
}

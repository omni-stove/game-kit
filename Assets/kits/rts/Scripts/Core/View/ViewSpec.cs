using GameKit.Core;

namespace Rts.Core
{
    // マウスで遊ぶ画面の調整値 (カメラの速さと範囲、選択の判定、ミニマップの大きさ)。長さはマスの幅を 1 とし、画面の長さはピクセルで書く。
    // カメラとミニマップの値は core の部品 (OverheadCamera・GridMinimap) にそのまま渡せるよう、core の調整値 (Camera・Minimap) に持つ。
    public sealed class ViewSpec
    {
        public const float DefaultPanSpeed = OverheadCameraSpec.DefaultPanSpeed;
        public const float DefaultEdgePanPixels = OverheadCameraSpec.DefaultEdgePanPixels;
        public const float DefaultRotateSpeed = OverheadCameraSpec.DefaultRotateSpeed;
        public const float DefaultZoomStep = OverheadCameraSpec.DefaultZoomStep;
        public const float DefaultMinDistance = OverheadCameraSpec.DefaultMinDistance;
        public const float DefaultMaxDistance = OverheadCameraSpec.DefaultMaxDistance;
        public const float DefaultStartDistance = OverheadCameraSpec.DefaultStartDistance;
        public const float DefaultPitch = OverheadCameraSpec.DefaultPitch;
        public const float DefaultBoundsMargin = OverheadCameraSpec.DefaultBoundsMargin;
        public const float DefaultDragPixels = 6f;
        public const float DefaultDoubleClickSeconds = 0.3f;
        public const float DefaultPickRadius = 0.4f;
        public const float DefaultMinimapSize = GridMinimapSpec.DefaultSize;
        public const float DefaultMinimapMargin = GridMinimapSpec.DefaultMargin;

        // マス 1 つの幅に収まるよう、core の既定より短く低くする。
        public static readonly HealthBarSpec DefaultHealthBar = new HealthBarSpec(width: 0.8f, height: 0.08f, depth: 0.1f, gap: 0.25f);

        // 描かない距離を持たず段も 1 つにして、距離でユニットと建物の見え方を変えない。
        public static readonly DetailSpec DefaultDetail = DetailSpec.Default;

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
            float minimapMargin = DefaultMinimapMargin,
            HealthBarSpec healthBar = null,
            DetailSpec detail = null)
        {
            Camera = new OverheadCameraSpec(panSpeed, edgePanPixels, rotateSpeed, zoomStep, minDistance, maxDistance, startDistance, pitch, boundsMargin);
            DragPixels = SpecGuard.NonNegativeFinite(dragPixels, nameof(dragPixels));
            DoubleClickSeconds = SpecGuard.NonNegativeFinite(doubleClickSeconds, nameof(doubleClickSeconds));
            PickRadius = SpecGuard.NonNegativeFinite(pickRadius, nameof(pickRadius));

            // core の引数名 (size・margin) で断られる前に rts の名前で調べ、断った項目を ParamName から ViewJson の項目名で示せるようにする。
            Minimap = new GridMinimapSpec(
                SpecGuard.Fraction(minimapSize, nameof(minimapSize)), SpecGuard.NonNegativeFinite(minimapMargin, nameof(minimapMargin)));
            HealthBar = healthBar ?? DefaultHealthBar;
            Detail = detail ?? DefaultDetail;
        }

        public static ViewSpec Default { get; } = new ViewSpec();

        public OverheadCameraSpec Camera { get; }

        public GridMinimapSpec Minimap { get; }

        // ユニットと建物の上に浮かべる仮の体力バーの寸法と、頭との隙間。
        public HealthBarSpec HealthBar { get; }

        // ユニットと建物の見た目を、カメラからの距離で切り替える段と描かない距離。
        public DetailSpec Detail { get; }

        // キーで動かすときの、1 秒に進むマスの数。画面の端に触れたときも同じ速さで動く。
        public float PanSpeed => Camera.PanSpeed;

        // カーソルが画面の端からこのピクセルの内に入ると、その向きへ動く。0 なら端では動かない。
        public float EdgePanPixels => Camera.EdgePanPixels;

        // 1 秒に回る角度。
        public float RotateSpeed => Camera.RotateSpeed;

        // ホイールの 1 目盛りで近づく・離れるマスの数。
        public float ZoomStep => Camera.ZoomStep;

        public float MinDistance => Camera.MinDistance;

        public float MaxDistance => Camera.MaxDistance;

        public float StartDistance => Camera.StartDistance;

        // 見下ろす角度 (地面からの度)。
        public float Pitch => Camera.Pitch;

        // 見ている点がマップの外へ出られるマスの数。
        public float BoundsMargin => Camera.BoundsMargin;

        // 押してからこのピクセルより動かすと、クリックでなく枠で囲む選択にする。
        public float DragPixels { get; }

        // 同じユニットをこの秒の内に 2 度クリックすると、画面に見えている同じ種類を全部選ぶ。
        public float DoubleClickSeconds { get; }

        // クリックした場所から、ユニットの体の縁までこのマスの内なら、そのユニットを指したとみなす。
        public float PickRadius { get; }

        // ミニマップの一辺の、画面の高さに対する割合。0 なら出さない。
        public float MinimapSize => Minimap.Size;

        // ミニマップを画面の左下の角から離すピクセル。
        public float MinimapMargin => Minimap.Margin;
    }
}

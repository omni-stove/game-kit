namespace GameKit.Core
{
    // 地図全体を 1 マス 1 画素で写すミニマップ (RTS など) の、画面での大きさと置き場所。
    public sealed class GridMinimapSpec
    {
        public const float DefaultSize = 0.28f;
        public const float DefaultMargin = 12f;

        public GridMinimapSpec(float size = DefaultSize, float margin = DefaultMargin)
        {
            Size = SpecGuard.Fraction(size, nameof(size));
            Margin = SpecGuard.NonNegativeFinite(margin, nameof(margin));
        }

        public static GridMinimapSpec Default { get; } = new GridMinimapSpec();

        // 長い方の辺の、画面の高さに対する割合。0 なら出さない。
        public float Size { get; }

        // 画面の左下の角から離すピクセル。
        public float Margin { get; }
    }
}

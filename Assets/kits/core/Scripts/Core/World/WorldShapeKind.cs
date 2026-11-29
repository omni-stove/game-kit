namespace GameKit.World
{
    // 値はマップファイル (WorldMapFile) にそのまま書くので、変えると書き出し済みのマップが読めなくなる
    public enum WorldShapeKind : byte
    {
        Mesh = 1,
        Box = 2,
        Capsule = 3,
        Sphere = 4,
    }
}

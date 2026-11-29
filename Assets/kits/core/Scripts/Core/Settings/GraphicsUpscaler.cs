namespace GameKit.Core
{
    // GameKit.Core は描画パイプラインを参照しないので、拡大のやり方は URP の型でなくこの列挙で持つ。
    public enum GraphicsUpscaler
    {
        Tier,
        Linear,
        Point,
        Fsr,
    }
}

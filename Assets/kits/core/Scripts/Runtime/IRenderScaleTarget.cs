using GameKit.Core;

namespace GameKit.Runtime
{
    // GameKit.Runtime は描画パイプラインを参照しないので、倍率の入れ先は描画パイプラインごとのアセンブリがこれで渡す。
    public interface IRenderScaleTarget
    {
        // 今の画質の段階の描画パイプラインに入れる。入れる先が無ければ false。
        bool Apply(float scale, GraphicsUpscaler upscaler);

        // 入れた倍率と拡大のやり方を、すべての段階で元に戻す。
        void Restore();
    }
}

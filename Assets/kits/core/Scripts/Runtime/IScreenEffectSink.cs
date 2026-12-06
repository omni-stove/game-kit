using GameKit.Core;

namespace GameKit.Runtime
{
    // GameKit.Runtime は描画パイプラインを参照しないので、画面効果の入れ先は描画パイプラインごとのアセンブリがこれで渡す。
    public interface IScreenEffectSink
    {
        // 毎フレーム、効果ごとの強さ (0〜1) を受けて画面に当てる。全部 0 なら効果を消す。
        void Apply(ScreenEffectWeights weights);
    }
}

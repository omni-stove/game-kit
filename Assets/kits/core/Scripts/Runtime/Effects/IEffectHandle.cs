namespace GameKit.Runtime
{
    // 出し方ごとに止め方と終わり方が違う (プレハブは粒が消えるまで待つ、別の kit は自前の再生を持つ) ので、呼び手はこの口だけを見る。
    public interface IEffectHandle
    {
        bool IsFinished { get; }

        void Stop(bool immediate);
    }
}

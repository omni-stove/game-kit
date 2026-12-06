namespace Adv.Core
{
    // 遊んでいる最中の 1 つの段階。終えたら CaseProgress.CompleteStage に自分を渡して次の段階へ進ませる。
    public interface IStageRun
    {
        StageSpec Stage { get; }

        // 保存に書く段階の中の位置。意味は段階の種類が決め、同じ値を IStageType.Begin に渡すと同じところから始める。
        int Position { get; }

        void Start();

        // 終える前に別の章や保存へ移ったときに呼ぶ。止めた後で CompleteStage を呼ばないようにする。
        void Halt();
    }
}

namespace GameKit.Core
{
    // カットを最後まで流してから次の命令へ進む。
    public sealed class StoryCutscene
    {
        public StoryCutscene(string cutsceneId, string skipTo = null)
        {
            CutsceneId = SpecLists.Id(cutsceneId, nameof(cutsceneId));
            SkipTo = SpecGuard.ReferenceId(skipTo);
        }

        public string CutsceneId { get; }

        // 飛ばしたときの飛び先。空なら次の命令へ進む。
        public string SkipTo { get; }
    }

    // カメラをカットの 1 つのショットへ動かしてそこで止め、すぐ次の命令へ進む。
    public sealed class StoryShot
    {
        public StoryShot(string cutsceneId, string shotId, string skipTo = null)
        {
            CutsceneId = SpecLists.Id(cutsceneId, nameof(cutsceneId));
            ShotId = SpecLists.Id(shotId, nameof(shotId));
            SkipTo = SpecGuard.ReferenceId(skipTo);
        }

        public string CutsceneId { get; }

        public string ShotId { get; }

        // 飛ばしたときの飛び先。空なら次の命令へ進む。
        public string SkipTo { get; }
    }
}

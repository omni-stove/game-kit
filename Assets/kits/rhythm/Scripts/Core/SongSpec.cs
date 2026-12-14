using GameKit.Core;

namespace Rhythm.Core
{
    // 1 曲の 1 つの難易度。音・譜面・名前は型を持たず、キーの文字列で引かせる。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class SongSpec
    {
        public const int DefaultDifficulty = 1;

        public SongSpec(string id, string audioId, string chartId, int difficulty = DefaultDifficulty, string nameKey = null)
        {
            Id = SpecGuard.RequiredReferenceId(id, nameof(id));
            AudioId = SpecGuard.RequiredReferenceId(audioId, nameof(audioId));
            ChartId = SpecGuard.RequiredReferenceId(chartId, nameof(chartId));
            Difficulty = SpecGuard.AtLeast(difficulty, 1, nameof(difficulty));
            NameKey = SpecGuard.NameKey(nameKey);
        }

        public string Id { get; }

        public string AudioId { get; }

        public string ChartId { get; }

        public int Difficulty { get; }

        public string NameKey { get; }
    }
}

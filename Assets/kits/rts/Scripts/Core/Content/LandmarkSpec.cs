using System.Collections.Generic;
using GameKit.Core;
using GameKit.Navigation;

namespace Rts.Core
{
    // マップの名前付きの目印。画面には nameKey の文言を出し、声では reading と aliases で呼ぶ。
    // 読みを表示名から作らないのは、表示名が言語ごとの文言で、声の照合に使う形とは別に直したいため。
    public sealed class LandmarkSpec
    {
        public LandmarkSpec(string id, Cell cell, string reading, IReadOnlyList<string> aliases = null, string nameKey = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            Cell = cell;
            NameKey = SpecGuard.NameKey(nameKey);
            Voice = new VoiceCandidate(Id, reading, aliases);
        }

        public string Id { get; }

        public Cell Cell { get; }

        public string NameKey { get; }

        public string Reading => Voice.Reading;

        public IReadOnlyList<string> Aliases => Voice.Aliases;

        // 声の命令の枠に入れる候補。Id は目印の Id。
        public VoiceCandidate Voice { get; }
    }
}

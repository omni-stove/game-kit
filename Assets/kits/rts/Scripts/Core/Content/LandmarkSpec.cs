using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Navigation;

namespace Rts.Core
{
    // マップの名前付きの目印。画面には nameKey の文言を出し、声では reading と aliases で呼ぶ。
    // 読みを表示名から作らないのは、表示名が言語ごとの文言で、声の照合に使う形とは別に直したいため。
    // reading を null にした目印は、声の言語のファイル (voice の landmarks) に読みが無ければ声で呼べない。
    // コードの既定のマップが読みを持たないのは、読みが言語ごとの言葉で、同梱の JSON だけに置くため。
    public sealed class LandmarkSpec
    {
        public LandmarkSpec(string id, Cell cell, string reading = null, IReadOnlyList<string> aliases = null, string nameKey = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            Cell = cell;
            NameKey = SpecGuard.NameKey(nameKey);
            if (reading == null)
            {
                if (aliases != null && aliases.Count > 0)
                {
                    throw new ArgumentException("landmark '" + Id + "' has aliases but no reading", nameof(aliases));
                }

                return;
            }

            Voice = new VoiceCandidate(Id, reading, aliases);
        }

        public string Id { get; }

        public Cell Cell { get; }

        public string NameKey { get; }

        // 読みが無ければ空。
        public string Reading => Voice?.Reading ?? string.Empty;

        public IReadOnlyList<string> Aliases => Voice?.Aliases ?? Array.Empty<string>();

        // 声の命令の枠に入れる候補。Id は目印の Id。読みが無ければ null。
        public VoiceCandidate Voice { get; }
    }
}

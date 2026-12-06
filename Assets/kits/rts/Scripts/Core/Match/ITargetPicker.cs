using System.Collections.Generic;

namespace Rts.Core
{
    // 狙う相手の選び方。combat の武器の targetingId で選ぶ。
    public interface ITargetPicker
    {
        // candidates は 1 つ以上あり、選んだ要素の添字を返す。同じ候補なら同じ添字を返す (試合を同じ結果にするため)。
        int Pick(IReadOnlyList<TargetCandidate> candidates);
    }
}

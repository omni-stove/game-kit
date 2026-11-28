using System.Collections.Generic;

namespace GameKit.Core
{
    // 手順は列挙ではなくキーの文字列で持つ。ジャンルごとに手順を足しても core を変えずに済むようにするため。
    public interface ITutorialProgress
    {
        IReadOnlyList<string> Steps { get; }

        bool IsComplete { get; }

        int CurrentIndex { get; }

        string Current { get; }

        int Hits { get; }

        int HitsRequired { get; }
    }
}

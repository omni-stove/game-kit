using System;
using GameKit.Core;

namespace Adv.Core
{
    // セーブスロット 1 つに書く中身。事件の進み具合と、既読スキップに使う既読の記録を一緒に戻す。
    public sealed class CaseSave
    {
        public CaseSave(CaseState state, StoryReadLog readLog)
        {
            State = state ?? throw new ArgumentNullException(nameof(state));
            ReadLog = readLog ?? throw new ArgumentNullException(nameof(readLog));
        }

        public CaseState State { get; }

        public StoryReadLog ReadLog { get; }
    }
}

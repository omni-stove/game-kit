using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 画面スタックが 1 度動いた結果。画面を出し入れする側は、閉じた画面を隠し、いちばん上の画面に入力を渡して選んでいた位置を見せ直す。
    public sealed class ScreenStackChange
    {
        internal ScreenStackChange(ScreenStackChangeKind kind, IReadOnlyList<ScreenStackEntry> closed, ScreenStackEntry top, MenuTransition transition)
        {
            Kind = kind;
            Closed = closed ?? Array.Empty<ScreenStackEntry>();
            Top = top;
            Transition = transition;
        }

        public ScreenStackChangeKind Kind { get; }

        // 閉じた画面。上から順に並べる。
        public IReadOnlyList<ScreenStackEntry> Closed { get; }

        // 動いた後のいちばん上の画面。すべて閉じたら null
        public ScreenStackEntry Top { get; }

        // Leave のときだけ入る。
        public MenuTransition Transition { get; }

        // 動いた後のいちばん上の画面で選んでいる位置。Back なら、下の画面で選んでいた位置に戻る。すべて閉じたら MenuFocus.None
        public int Selected => Top != null ? Top.Selected : MenuFocus.None;
    }
}

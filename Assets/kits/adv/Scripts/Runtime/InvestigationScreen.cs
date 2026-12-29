using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Runtime
{
    // 調査の画面に今見せる物。文は TextLookup で引いた後のもの。
    public sealed class InvestigationScreen
    {
        public InvestigationScreen(string placeName, IReadOnlyList<SpotMark> spots, int pointed, bool busy)
        {
            PlaceName = RubyText.BodyOf(placeName);
            Spots = spots ?? Array.Empty<SpotMark>();
            Pointed = pointed;
            Busy = busy;
        }

        public string PlaceName { get; }

        // 今の場所で今のフラグで調べられる所。後のものほど上に重なる。
        public IReadOnlyList<SpotMark> Spots { get; }

        // カーソルが指している Spots の中の番号。調べる所が無ければ -1
        public int Pointed { get; }

        // 調べたり話を聞いたりしたスクリプトを流している間は true。カーソルを隠すのに使う。
        public bool Busy { get; }
    }
}

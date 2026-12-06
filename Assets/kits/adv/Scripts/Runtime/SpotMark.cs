using UnityEngine;

namespace Adv.Runtime
{
    // 調査の画面に描く調べる所の 1 つ。
    public readonly struct SpotMark
    {
        public SpotMark(string spotId, Rect area, bool examined)
        {
            SpotId = spotId ?? string.Empty;
            Area = area;
            Examined = examined;
        }

        public string SpotId { get; }

        // 背景の絵の幅と高さを 1 とした割合。原点は左上で、y は下へ向かって増える。
        public Rect Area { get; }

        // 1 度でも調べ終えたら true。印を付けるのに使う。
        public bool Examined { get; }
    }
}

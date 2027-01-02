using System;
using System.Collections.Generic;
using System.Globalization;

namespace Rhythm.Core
{
    // Resources/Rhythm/input.json の操作の名前。名前の食い違いを同梱の JSON を読むテストで見つけるため、ここに 1 か所で持つ。
    // レーンの数は tuning.json で変えられるので、レーンの操作は数を受けて名前を作る。
    public static class InputActions
    {
        public const string MapName = "Rhythm";

        public const string LanePrefix = "Lane";

        // 一時停止と設定の画面を開け閉めする。ゲームが前の版の input.json を使っていても遊べるよう、無くても断らない。
        public const string Pause = "Pause";

        public const string PausePath = MapName + "/" + Pause;

        // Game のレーンと同じく 0 から数える。
        public static string Lane(int lane)
        {
            if (lane < 0 || lane >= GameKit.Core.Chart.MaxLanes)
            {
                throw new ArgumentOutOfRangeException(nameof(lane), lane, "lane must be between 0 and " + (GameKit.Core.Chart.MaxLanes - 1));
            }

            return LanePrefix + lane.ToString(CultureInfo.InvariantCulture);
        }

        public static IReadOnlyList<string> Lanes(int laneCount)
        {
            if (laneCount < 1 || laneCount > GameKit.Core.Chart.MaxLanes)
            {
                throw new ArgumentOutOfRangeException(nameof(laneCount), laneCount, "laneCount must be between 1 and " + GameKit.Core.Chart.MaxLanes);
            }

            var names = new string[laneCount];
            for (var lane = 0; lane < laneCount; lane++)
            {
                names[lane] = Lane(lane);
            }

            return names;
        }
    }
}

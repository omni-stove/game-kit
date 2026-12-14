using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 0〜1 の割合でなく 0〜合計の点を受けるのは、整数の乱数を引く呼び手が割合へ直す丸めで隣の候補へずれないようにするため。乱数の引き方は呼び手が決める。
    public static class WeightedPick
    {
        public static int Index(IReadOnlyList<double> weights, double point)
        {
            return Index(weights, weight => weight, point);
        }

        public static int Index<T>(IReadOnlyList<T> items, Func<T, double> weightOf, double point)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            if (weightOf == null)
            {
                throw new ArgumentNullException(nameof(weightOf));
            }

            if (!(point >= 0.0) || double.IsPositiveInfinity(point))
            {
                throw new ArgumentOutOfRangeException(nameof(point), point, "point must be finite and not negative");
            }

            var lastPositive = -1;
            for (var i = 0; i < items.Count; i++)
            {
                var weight = weightOf(items[i]);
                if (!(weight >= 0.0) || double.IsPositiveInfinity(weight))
                {
                    throw new ArgumentException("weight at " + i + " is " + weight + ", not a finite non-negative value", nameof(items));
                }

                if (weight > 0.0)
                {
                    lastPositive = i;
                }
            }

            if (lastPositive < 0)
            {
                throw new ArgumentException("items must have at least one positive weight", nameof(items));
            }

            var reached = 0.0;
            for (var i = 0; i <= lastPositive; i++)
            {
                var weight = weightOf(items[i]);
                if (weight <= 0.0)
                {
                    continue;
                }

                reached += weight;
                if (point < reached)
                {
                    return i;
                }
            }

            // 呼び手が別の順や精度で足した合計を point の幅にすると、丸めの差で足した値をわずかに越えることがある。
            return lastPositive;
        }
    }
}

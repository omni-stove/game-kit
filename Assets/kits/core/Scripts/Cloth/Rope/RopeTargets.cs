using System;
using Unity.Collections;
using Unity.Mathematics;

namespace GameKit.Cloth
{
    public static class RopeTargets
    {
        public static void Fill(float3 start, float3 end, NativeArray<float3> targets)
        {
            if (!targets.IsCreated)
            {
                throw new ArgumentException("the target array is not created", nameof(targets));
            }

            if (targets.Length < 2)
            {
                throw new ArgumentException($"a rope needs at least 2 targets, got {targets.Length}", nameof(targets));
            }

            if (!math.all(math.isfinite(start)))
            {
                throw new ArgumentOutOfRangeException(nameof(start), start, "must be finite");
            }

            if (!math.all(math.isfinite(end)))
            {
                throw new ArgumentOutOfRangeException(nameof(end), end, "must be finite");
            }

            var last = targets.Length - 1;
            for (var i = 0; i < last; i++)
            {
                targets[i] = math.lerp(start, end, (float)i / last);
            }

            // 割り算の丸めで終端がずれると Pin した端が手元から離れるので、最後は end をそのまま置く。
            targets[last] = end;
        }
    }
}

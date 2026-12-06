using System;
using System.Numerics;
using GameKit.Core;

namespace RailShooter.Core
{
    // くぐると体力が戻る輪。道のり At の、道筋の向きに対する横と縦に Offset ずれた所に立つ。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class RingSpec
    {
        public RingSpec(float at, Vector2 offset = default)
        {
            if (float.IsNaN(offset.X) || float.IsNaN(offset.Y) || float.IsInfinity(offset.X) || float.IsInfinity(offset.Y))
            {
                throw new ArgumentException("offset must be finite", nameof(offset));
            }

            // 0 の輪は、自機が 0 から先へ進む歩でまたぐことがないので、くぐれない。
            At = SpecGuard.PositiveFinite(at, nameof(at));
            Offset = offset;
        }

        public float At { get; }

        public Vector2 Offset { get; }
    }
}

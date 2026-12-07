using System;
using System.Numerics;
using GameKit.World;

namespace GameKit.Samples.Arena.Core
{
    // ステージに置く傾かない箱。床・壁・障害物の当たりと見た目を同じ値から作る。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public readonly struct StageBox
    {
        public StageBox(Vector3 center, Vector3 size)
        {
            if (!WorldGeometry.IsFinite(center))
            {
                throw new ArgumentOutOfRangeException(nameof(center), center, "center must be finite");
            }

            // 厚みの無い箱は当たりを持たず、見た目だけの壁になってしまう。
            if (!(size.X > 0f && size.Y > 0f && size.Z > 0f) || !WorldGeometry.IsFinite(size))
            {
                throw new ArgumentOutOfRangeException(nameof(size), size, "every side of size must be a finite value above 0");
            }

            Center = center;
            Size = size;
        }

        public Vector3 Center { get; }

        public Vector3 Size { get; }

        public Vector3 HalfExtents => Size * 0.5f;

        public Vector3 Min => Center - HalfExtents;

        public Vector3 Max => Center + HalfExtents;
    }
}

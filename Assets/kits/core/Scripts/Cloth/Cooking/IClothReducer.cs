using System.Collections.Generic;

namespace GameKit.Cloth
{
    public interface IClothReducer
    {
        // weldedPins は溶接後の粒子ごとの Pin の重み。粒子の代表の頂点だけでは継ぎ目の片側の固定を見落とすので、Cooker がまとめた値を渡す。
        ClothParticleMesh Reduce(ClothParticleMesh welded, IReadOnlyList<float> weldedPins, ClothPart part);
    }

    public sealed class ClothNoReducer : IClothReducer
    {
        public static readonly ClothNoReducer Instance = new ClothNoReducer();

        public ClothParticleMesh Reduce(ClothParticleMesh welded, IReadOnlyList<float> weldedPins, ClothPart part)
        {
            if (welded == null)
            {
                throw new System.ArgumentNullException(nameof(welded));
            }

            var sources = new int[welded.ParticleCount];
            for (var i = 0; i < sources.Length; i++)
            {
                sources[i] = i;
            }

            return new ClothParticleMesh(welded.Positions, welded.Triangles, sources);
        }
    }
}

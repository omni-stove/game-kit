namespace GameKit.Cloth
{
    public interface IClothReducer
    {
        ClothParticleMesh Reduce(ClothParticleMesh welded, ClothPart part);
    }

    public sealed class ClothNoReducer : IClothReducer
    {
        public static readonly ClothNoReducer Instance = new ClothNoReducer();

        public ClothParticleMesh Reduce(ClothParticleMesh welded, ClothPart part)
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

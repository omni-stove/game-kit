using UnityEngine;

namespace GameKit.Cloth
{
    internal sealed class ClothSelfCollisionGpuKernels
    {
        public static readonly string[] Names =
        {
            nameof(TriangleLeaves),
            nameof(EdgeLeaves),
            nameof(SceneBounds),
            nameof(MortonKeys),
            nameof(BitonicSort),
            nameof(PlaceLeaves),
            nameof(BuildInternal),
            nameof(Refit),
            nameof(ResetContacts),
            nameof(GatherSelfVertices),
            nameof(GatherSelfEdges),
            nameof(GatherOtherVertices),
            nameof(GatherOtherEdges),
            nameof(PrepareContactArgs),
            nameof(ClearSums),
            nameof(SolveContacts),
            nameof(ApplySums),
        };

        public ClothSelfCollisionGpuKernels(ComputeShader shader)
        {
            Shader = shader;
            TriangleLeaves = shader.FindKernel(nameof(TriangleLeaves));
            EdgeLeaves = shader.FindKernel(nameof(EdgeLeaves));
            SceneBounds = shader.FindKernel(nameof(SceneBounds));
            MortonKeys = shader.FindKernel(nameof(MortonKeys));
            BitonicSort = shader.FindKernel(nameof(BitonicSort));
            PlaceLeaves = shader.FindKernel(nameof(PlaceLeaves));
            BuildInternal = shader.FindKernel(nameof(BuildInternal));
            Refit = shader.FindKernel(nameof(Refit));
            ResetContacts = shader.FindKernel(nameof(ResetContacts));
            GatherSelfVertices = shader.FindKernel(nameof(GatherSelfVertices));
            GatherSelfEdges = shader.FindKernel(nameof(GatherSelfEdges));
            GatherOtherVertices = shader.FindKernel(nameof(GatherOtherVertices));
            GatherOtherEdges = shader.FindKernel(nameof(GatherOtherEdges));
            PrepareContactArgs = shader.FindKernel(nameof(PrepareContactArgs));
            ClearSums = shader.FindKernel(nameof(ClearSums));
            SolveContacts = shader.FindKernel(nameof(SolveContacts));
            ApplySums = shader.FindKernel(nameof(ApplySums));
        }

        public ComputeShader Shader { get; }

        public int TriangleLeaves { get; }

        public int EdgeLeaves { get; }

        public int SceneBounds { get; }

        public int MortonKeys { get; }

        public int BitonicSort { get; }

        public int PlaceLeaves { get; }

        public int BuildInternal { get; }

        public int Refit { get; }

        public int ResetContacts { get; }

        public int GatherSelfVertices { get; }

        public int GatherSelfEdges { get; }

        public int GatherOtherVertices { get; }

        public int GatherOtherEdges { get; }

        public int PrepareContactArgs { get; }

        public int ClearSums { get; }

        public int SolveContacts { get; }

        public int ApplySums { get; }

        public bool AllSupported()
        {
            foreach (var name in Names)
            {
                if (!Shader.IsSupported(Shader.FindKernel(name)))
                {
                    return false;
                }
            }

            return true;
        }
    }
}

using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

namespace GameKit.Cloth
{
    internal static class ClothGpuIds
    {
        public const int ThreadGroupSize = 64;

        public static readonly int RestPositions = Shader.PropertyToID("_RestPositions");
        public static readonly int SkinWeights = Shader.PropertyToID("_SkinWeights");
        public static readonly int SkinMatrices = Shader.PropertyToID("_SkinMatrices");
        public static readonly int Targets = Shader.PropertyToID("_Targets");
        public static readonly int InverseMasses = Shader.PropertyToID("_InverseMasses");
        public static readonly int MaxDistances = Shader.PropertyToID("_MaxDistances");
        public static readonly int StretchConstraints = Shader.PropertyToID("_StretchConstraints");
        public static readonly int BendConstraints = Shader.PropertyToID("_BendConstraints");
        public static readonly int Colliders = Shader.PropertyToID("_Colliders");
        public static readonly int Positions = Shader.PropertyToID("_Positions");
        public static readonly int Velocities = Shader.PropertyToID("_Velocities");
        public static readonly int PreviousTargets = Shader.PropertyToID("_PreviousTargets");
        public static readonly int SubstepTargets = Shader.PropertyToID("_SubstepTargets");
        public static readonly int SubstepStarts = Shader.PropertyToID("_SubstepStarts");
        public static readonly int ShapeLambdas = Shader.PropertyToID("_ShapeLambdas");
        public static readonly int StretchLambdas = Shader.PropertyToID("_StretchLambdas");
        public static readonly int BendLambdas = Shader.PropertyToID("_BendLambdas");
        public static readonly int Lambdas = Shader.PropertyToID("_Lambdas");

        public static readonly int ParticleCount = Shader.PropertyToID("_ParticleCount");
        public static readonly int ColliderCount = Shader.PropertyToID("_ColliderCount");
        public static readonly int LambdaCount = Shader.PropertyToID("_LambdaCount");
        public static readonly int ConstraintOffset = Shader.PropertyToID("_ConstraintOffset");
        public static readonly int ConstraintCount = Shader.PropertyToID("_ConstraintCount");
        public static readonly int IsLastSubstep = Shader.PropertyToID("_IsLastSubstep");
        public static readonly int SubstepT = Shader.PropertyToID("_SubstepT");
        public static readonly int SubstepDeltaTime = Shader.PropertyToID("_SubstepDeltaTime");
        public static readonly int Damping = Shader.PropertyToID("_Damping");
        public static readonly int Alpha = Shader.PropertyToID("_Alpha");
        public static readonly int ShapeAlpha = Shader.PropertyToID("_ShapeAlpha");
        public static readonly int Thickness = Shader.PropertyToID("_Thickness");
        public static readonly int RestThickness = Shader.PropertyToID("_RestThickness");
        public static readonly int Friction = Shader.PropertyToID("_Friction");
        public static readonly int WorldFollow = Shader.PropertyToID("_WorldFollow");
        public static readonly int LocalFollow = Shader.PropertyToID("_LocalFollow");
        public static readonly int Gravity = Shader.PropertyToID("_Gravity");
        public static readonly int WorldDelta = Shader.PropertyToID("_WorldDelta");

        public static readonly int Particles = Shader.PropertyToID("_Particles");
        public static readonly int Bindings = Shader.PropertyToID("_Bindings");
        public static readonly int BoundVertices = Shader.PropertyToID("_BoundVertices");
        public static readonly int VertexGroups = Shader.PropertyToID("_VertexGroups");
        public static readonly int GroupStarts = Shader.PropertyToID("_GroupStarts");
        public static readonly int GroupTriangles = Shader.PropertyToID("_GroupTriangles");
        public static readonly int LocalPositions = Shader.PropertyToID("_LocalPositions");
        public static readonly int PositionStream = Shader.PropertyToID("_PositionStream");
        public static readonly int NormalStream = Shader.PropertyToID("_NormalStream");
        public static readonly int BoundCount = Shader.PropertyToID("_BoundCount");
        public static readonly int PositionStride = Shader.PropertyToID("_PositionStride");
        public static readonly int PositionOffset = Shader.PropertyToID("_PositionOffset");
        public static readonly int NormalStride = Shader.PropertyToID("_NormalStride");
        public static readonly int NormalOffset = Shader.PropertyToID("_NormalOffset");
        public static readonly int WorldToLocal = Shader.PropertyToID("_WorldToLocal");

        public static readonly int LeafTriangles = Shader.PropertyToID("_LeafTriangles");
        public static readonly int LeafEdges = Shader.PropertyToID("_LeafEdges");
        public static readonly int LeafFrom = Shader.PropertyToID("_LeafFrom");
        public static readonly int LeafTo = Shader.PropertyToID("_LeafTo");
        public static readonly int LeafMin = Shader.PropertyToID("_LeafMin");
        public static readonly int LeafMax = Shader.PropertyToID("_LeafMax");
        public static readonly int Scene = Shader.PropertyToID("_Scene");
        public static readonly int Keys = Shader.PropertyToID("_Keys");
        public static readonly int LeafPrimitives = Shader.PropertyToID("_LeafPrimitives");
        public static readonly int NodeMin = Shader.PropertyToID("_NodeMin");
        public static readonly int NodeMax = Shader.PropertyToID("_NodeMax");
        public static readonly int Left = Shader.PropertyToID("_Left");
        public static readonly int Right = Shader.PropertyToID("_Right");
        public static readonly int Parents = Shader.PropertyToID("_Parents");
        public static readonly int Visits = Shader.PropertyToID("_Visits");
        public static readonly int Triangles = Shader.PropertyToID("_Triangles");
        public static readonly int Edges = Shader.PropertyToID("_Edges");
        public static readonly int OtherTriangles = Shader.PropertyToID("_OtherTriangles");
        public static readonly int OtherEdges = Shader.PropertyToID("_OtherEdges");
        public static readonly int OtherRestPositions = Shader.PropertyToID("_OtherRestPositions");
        public static readonly int OtherPositions = Shader.PropertyToID("_OtherPositions");
        public static readonly int Contacts = Shader.PropertyToID("_Contacts");
        public static readonly int ContactCount = Shader.PropertyToID("_ContactCount");
        public static readonly int ContactArgs = Shader.PropertyToID("_ContactArgs");
        public static readonly int Sums = Shader.PropertyToID("_Sums");
        public static readonly int LeafCount = Shader.PropertyToID("_LeafCount");
        public static readonly int SortCount = Shader.PropertyToID("_SortCount");
        public static readonly int SortK = Shader.PropertyToID("_SortK");
        public static readonly int SortJ = Shader.PropertyToID("_SortJ");
        public static readonly int TreeLeafCount = Shader.PropertyToID("_TreeLeafCount");
        public static readonly int EdgeCount = Shader.PropertyToID("_EdgeCount");
        public static readonly int ContactCapacity = Shader.PropertyToID("_ContactCapacity");

        public static int Groups(int count)
        {
            return (count + ThreadGroupSize - 1) / ThreadGroupSize;
        }

        // 空のバッファは作れないので、要素が無くても 1 つ分を確保し、数は別の引数で kernel に渡す。
        public static GraphicsBuffer Structured<T>(int count)
            where T : struct
        {
            return new GraphicsBuffer(GraphicsBuffer.Target.Structured, count > 0 ? count : 1, UnsafeUtility.SizeOf<T>());
        }

        public static void Release(ref GraphicsBuffer buffer)
        {
            buffer?.Release();
            buffer = null;
        }
    }
}

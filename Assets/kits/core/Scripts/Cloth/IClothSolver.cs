using System;
using Unity.Collections;
using Unity.Mathematics;

namespace GameKit.Cloth
{
    public enum ClothSolverKind
    {
        Cpu,
        Gpu,
        GpuAsync,
    }

    public interface IClothSolver : IDisposable
    {
        ClothSolverKind Kind { get; }

        bool IsInitialized { get; }

        int ParticleCount { get; }

        void Initialize(ClothCookedData cooked, ClothMotionSpec motion);

        void Step(float deltaTime, NativeArray<float3> skinnedWorldPositions, NativeArray<ClothColliderShape> worldColliders);

        // GpuAsync は読み戻しが済むまで前の結果を返せないので、取り出せたかを返す。
        bool TryCopyPositions(NativeArray<float3> destination);
    }
}

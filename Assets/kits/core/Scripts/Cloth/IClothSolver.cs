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

        // ワールドの慣性はメッシュの動きと骨の動きを分けて扱うので、目標位置だけでなくメッシュの行列も Step の前に受け取る。
        void SetWorldTransform(float4x4 localToWorld);

        void Step(float deltaTime, NativeArray<float3> skinnedWorldPositions, NativeArray<ClothColliderShape> worldColliders);

        // GpuAsync は読み戻しが済むまで前の結果を返せないので、取り出せたかを返す。
        bool TryCopyPositions(NativeArray<float3> destination);
    }
}

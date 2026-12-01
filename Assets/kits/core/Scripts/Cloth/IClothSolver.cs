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

        bool SolvesSelfCollision { get; }

        // 部位ごとに別のソルバーで解くので、ほかの布は自分の Step の間は動かない面として当てる。
        // 縫い目で接する部位どうしを押し合わせないよう、焼いた位置で元から厚みより近い組を外すため、restPositions も受け取る。
        void SetOtherCloths(NativeArray<float3> restPositions, NativeArray<int3> triangles);

        void SetOtherClothPositions(NativeArray<float3> worldPositions);
    }
}

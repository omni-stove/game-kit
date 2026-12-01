using UnityEngine;

namespace GameKit.Cloth
{
    internal sealed class ClothGpuKernels
    {
        private const string SkinName = "Skin";
        private const string SnapName = "Snap";
        private const string CarryOverName = "CarryOver";
        private const string IntegrateName = "Integrate";
        private const string ClearLambdasName = "ClearLambdas";
        private const string SolveStretchName = "SolveStretch";
        private const string SolveBendName = "SolveBend";
        private const string SolveParticlesName = "SolveParticles";
        private const string UpdateVelocitiesName = "UpdateVelocities";
        private const string StoreTargetsName = "StoreTargets";
        private const string FollowName = "Follow";
        private const string NormalsName = "Normals";

        private static readonly string[] SimulationNames =
        {
            SnapName,
            CarryOverName,
            IntegrateName,
            ClearLambdasName,
            SolveStretchName,
            SolveBendName,
            SolveParticlesName,
            UpdateVelocitiesName,
            StoreTargetsName,
        };

        private static readonly string[] FollowNames = { FollowName, NormalsName };

        private ClothGpuKernels(ComputeShader skinning, ComputeShader simulation, ComputeShader follow, ComputeShader selfCollision)
        {
            Skinning = skinning;
            Simulation = simulation;
            Follow = follow;
            SelfCollision = new ClothSelfCollisionGpuKernels(selfCollision);
            Skin = skinning.FindKernel(SkinName);
            Snap = simulation.FindKernel(SnapName);
            CarryOver = simulation.FindKernel(CarryOverName);
            Integrate = simulation.FindKernel(IntegrateName);
            ClearLambdas = simulation.FindKernel(ClearLambdasName);
            SolveStretch = simulation.FindKernel(SolveStretchName);
            SolveBend = simulation.FindKernel(SolveBendName);
            SolveParticles = simulation.FindKernel(SolveParticlesName);
            UpdateVelocities = simulation.FindKernel(UpdateVelocitiesName);
            StoreTargets = simulation.FindKernel(StoreTargetsName);
            FollowVertices = follow.FindKernel(FollowName);
            Normals = follow.FindKernel(NormalsName);
        }

        public ComputeShader Skinning { get; }

        public ComputeShader Simulation { get; }

        public ComputeShader Follow { get; }

        public ClothSelfCollisionGpuKernels SelfCollision { get; }

        public int Skin { get; }

        public int Snap { get; }

        public int CarryOver { get; }

        public int Integrate { get; }

        public int ClearLambdas { get; }

        public int SolveStretch { get; }

        public int SolveBend { get; }

        public int SolveParticles { get; }

        public int UpdateVelocities { get; }

        public int StoreTargets { get; }

        public int FollowVertices { get; }

        public int Normals { get; }

        public static ClothGpuAvailability TryResolve(ClothGpuShaders shaders, out ClothGpuKernels kernels)
        {
            kernels = null;
            if (!SystemInfo.supportsComputeShaders)
            {
                return ClothGpuAvailability.NoComputeShaders;
            }

            shaders ??= new ClothGpuShaders();
            var skinning = shaders.ResolveSkinning();
            var simulation = shaders.ResolveSimulation();
            var follow = shaders.ResolveFollow();
            var selfCollision = shaders.ResolveSelfCollision();
            if (skinning == null || simulation == null || follow == null || selfCollision == null)
            {
                return ClothGpuAvailability.ShaderMissing;
            }

            // 差し替えた Compute Shader に kernel が欠けていると FindKernel が例外を投げるので、先に HasKernel で確かめる。
            if (!skinning.HasKernel(SkinName)
                || !HasAll(simulation, SimulationNames)
                || !HasAll(follow, FollowNames)
                || !HasAll(selfCollision, ClothSelfCollisionGpuKernels.Names))
            {
                return ClothGpuAvailability.ShaderMissing;
            }

            var resolved = new ClothGpuKernels(skinning, simulation, follow, selfCollision);
            if (!resolved.AllSupported())
            {
                return ClothGpuAvailability.KernelUnsupported;
            }

            kernels = resolved;
            return ClothGpuAvailability.Available;
        }

        private bool AllSupported()
        {
            return Skinning.IsSupported(Skin)
                && Simulation.IsSupported(Snap)
                && Simulation.IsSupported(CarryOver)
                && Simulation.IsSupported(Integrate)
                && Simulation.IsSupported(ClearLambdas)
                && Simulation.IsSupported(SolveStretch)
                && Simulation.IsSupported(SolveBend)
                && Simulation.IsSupported(SolveParticles)
                && Simulation.IsSupported(UpdateVelocities)
                && Simulation.IsSupported(StoreTargets)
                && Follow.IsSupported(FollowVertices)
                && Follow.IsSupported(Normals)
                && SelfCollision.AllSupported();
        }

        private static bool HasAll(ComputeShader shader, string[] names)
        {
            foreach (var name in names)
            {
                if (!shader.HasKernel(name))
                {
                    return false;
                }
            }

            return true;
        }
    }
}

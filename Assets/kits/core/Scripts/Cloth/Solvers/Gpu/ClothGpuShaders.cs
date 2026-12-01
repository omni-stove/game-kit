using System;
using UnityEngine;

namespace GameKit.Cloth
{
    public enum ClothGpuAvailability
    {
        Available,
        NoComputeShaders,
        ShaderMissing,
        KernelUnsupported,
    }

    [Serializable]
    public sealed class ClothGpuShaders
    {
        public const string SkinningResourcePath = "GameKitCloth/ClothSkinning";
        public const string SimulationResourcePath = "GameKitCloth/ClothSimulation";
        public const string FollowResourcePath = "GameKitCloth/ClothFollow";
        public const string SelfCollisionResourcePath = "GameKitCloth/ClothSelfCollision";

        [SerializeField, Tooltip("骨の行列から粒子の目標位置を出す Compute Shader。空なら Resources/" + SkinningResourcePath + " を使う")]
        private ComputeShader _skinning;

        [SerializeField, Tooltip("積分と拘束を解く Compute Shader。空なら Resources/" + SimulationResourcePath + " を使う")]
        private ComputeShader _simulation;

        [SerializeField, Tooltip("描画頂点を粒子に追従させ法線を作る Compute Shader。空なら Resources/" + FollowResourcePath + " を使う")]
        private ComputeShader _follow;

        [SerializeField, Tooltip("自己衝突とほかの布との衝突を解く Compute Shader。空なら Resources/" + SelfCollisionResourcePath + " を使う")]
        private ComputeShader _selfCollision;

        public ComputeShader Skinning
        {
            get => _skinning;
            set => _skinning = value;
        }

        public ComputeShader Simulation
        {
            get => _simulation;
            set => _simulation = value;
        }

        public ComputeShader Follow
        {
            get => _follow;
            set => _follow = value;
        }

        public ComputeShader SelfCollision
        {
            get => _selfCollision;
            set => _selfCollision = value;
        }

        public ComputeShader ResolveSkinning()
        {
            return _skinning != null ? _skinning : Resources.Load<ComputeShader>(SkinningResourcePath);
        }

        public ComputeShader ResolveSimulation()
        {
            return _simulation != null ? _simulation : Resources.Load<ComputeShader>(SimulationResourcePath);
        }

        public ComputeShader ResolveFollow()
        {
            return _follow != null ? _follow : Resources.Load<ComputeShader>(FollowResourcePath);
        }

        public ComputeShader ResolveSelfCollision()
        {
            return _selfCollision != null ? _selfCollision : Resources.Load<ComputeShader>(SelfCollisionResourcePath);
        }
    }
}

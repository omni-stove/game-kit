using System;
using UnityEngine;

namespace GameKit.Meshes
{
    [CreateAssetMenu(fileName = "MeshLodSetting", menuName = "Game Kit/Mesh LOD Setting")]
    public sealed class MeshLodSetting : ScriptableObject
    {
        [SerializeField]
        private MeshLodSpec _spec = new MeshLodSpec();

        public MeshLodSpec Spec
        {
            get => _spec ??= new MeshLodSpec();
            set => _spec = value ?? throw new ArgumentNullException(nameof(Spec));
        }
    }
}

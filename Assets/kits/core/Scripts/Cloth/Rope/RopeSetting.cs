using System;
using GameKit.Runtime;
using UnityEngine;

namespace GameKit.Cloth
{
    [CreateAssetMenu(fileName = "RopeSetting", menuName = "Game Kit/Rope Setting")]
    public sealed class RopeSetting : ScriptableObject
    {
        [SerializeField]
        private RopeSpec _spec = new RopeSpec();

        [SerializeField, Tooltip("縄の線の材質。空ならコードで作った仮の材質で描く")]
        private Material _lineMaterial;

        public RopeSpec Spec => _spec ??= new RopeSpec();

        public Material LineMaterial
        {
            get => _lineMaterial;
            set => _lineMaterial = value;
        }

        public Material ResolveLineMaterial()
        {
            return _lineMaterial != null ? _lineMaterial : StandInShapes.FallbackMaterial();
        }

        // Inspector で入った値は setter を通らないので、Cook や計算を始める前にここでまとめて見る。
        public void Validate()
        {
            try
            {
                Spec.Validate();
            }
            catch (ArgumentException e)
            {
                var source = string.IsNullOrEmpty(name) ? "(unnamed rope setting)" : name;
                throw new InvalidOperationException($"rope setting '{source}': {e.Message}", e);
            }
        }
    }
}

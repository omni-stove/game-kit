using System;
using UnityEngine;

namespace GameKit.Runtime
{
    // パーツの Id と、その絵を描く Renderer の組。パーツは名前でなく data の Id で引く。
    [Serializable]
    public sealed class FacePartBinding
    {
        public const int AllMaterials = -1;

        [SerializeField, Tooltip("face-parts の JSON の parts[].id")]
        private string _partId;

        [SerializeField, Tooltip("パーツの絵を GameKit/FacePart のマテリアルで描く Renderer")]
        private Renderer _renderer;

        [SerializeField, Tooltip("書くマテリアルの番号。-1 なら Renderer のすべてのマテリアル")]
        private int _materialIndex = AllMaterials;

        public FacePartBinding()
        {
        }

        public FacePartBinding(string partId, Renderer renderer, int materialIndex = AllMaterials)
        {
            if (materialIndex < AllMaterials)
            {
                throw new ArgumentOutOfRangeException(nameof(materialIndex), materialIndex, "material index must be -1 or a material slot");
            }

            _partId = partId;
            _renderer = renderer;
            _materialIndex = materialIndex;
        }

        public string PartId => _partId;

        public Renderer Renderer => _renderer;

        public int MaterialIndex => _materialIndex;
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth
{
    [CreateAssetMenu(fileName = "ClothSetting", menuName = "Game Kit/Cloth Setting")]
    public sealed class ClothSetting : ScriptableObject
    {
        [SerializeField, Tooltip("揺らすスキンメッシュ")]
        private Mesh _mesh;

        [SerializeField]
        private ClothPart[] _parts = Array.Empty<ClothPart>();

        [SerializeField, HideInInspector]
        private ClothCookedData[] _cooked = Array.Empty<ClothCookedData>();

        public Mesh Mesh
        {
            get => _mesh;
            set => _mesh = value;
        }

        public IReadOnlyList<ClothPart> Parts => _parts ?? Array.Empty<ClothPart>();

        public IReadOnlyList<ClothCookedData> Cooked => _cooked ?? Array.Empty<ClothCookedData>();

        public void SetParts(IEnumerable<ClothPart> parts)
        {
            if (parts == null)
            {
                throw new ArgumentNullException(nameof(parts));
            }

            var list = new List<ClothPart>();
            foreach (var part in parts)
            {
                list.Add(part ?? throw new ArgumentException("a cloth part is null", nameof(parts)));
            }

            CheckUniqueIds(list);
            _parts = list.ToArray();
        }

        public ClothPart FindPart(string id)
        {
            foreach (var part in Parts)
            {
                if (part != null && part.Id == id)
                {
                    return part;
                }
            }

            return null;
        }

        public ClothCookedData FindCooked(string partId)
        {
            foreach (var cooked in Cooked)
            {
                if (cooked != null && cooked.PartId == partId)
                {
                    return cooked;
                }
            }

            return null;
        }

        // 部位ごとに Cook し直せるよう、同じ Id の出力だけを置き換える。
        public void SetCooked(ClothCookedData cooked)
        {
            if (cooked == null)
            {
                throw new ArgumentNullException(nameof(cooked));
            }

            cooked.Validate();
            if (FindPart(cooked.PartId) == null)
            {
                throw new ArgumentException($"cloth setting '{name}' has no part '{cooked.PartId}'", nameof(cooked));
            }

            var list = new List<ClothCookedData>();
            foreach (var existing in Cooked)
            {
                if (existing != null && existing.PartId != cooked.PartId)
                {
                    list.Add(existing);
                }
            }

            list.Add(cooked);
            _cooked = list.ToArray();
        }

        public void ClearCooked()
        {
            _cooked = Array.Empty<ClothCookedData>();
        }

        // Inspector で入った値は setter を通らないので、Cook や計算を始める前にここでまとめて見る。
        public void Validate()
        {
            var source = string.IsNullOrEmpty(name) ? "(unnamed cloth setting)" : name;
            if (_mesh == null)
            {
                throw new InvalidOperationException($"cloth setting '{source}' has no mesh");
            }

            var parts = new List<ClothPart>();
            foreach (var part in Parts)
            {
                if (part == null)
                {
                    throw new InvalidOperationException($"cloth setting '{source}' has an empty part");
                }

                try
                {
                    part.Validate(_mesh.vertexCount);
                }
                catch (ArgumentException e)
                {
                    throw new InvalidOperationException($"cloth setting '{source}' part '{part.Id}': {e.Message}", e);
                }

                parts.Add(part);
            }

            try
            {
                CheckUniqueIds(parts);
            }
            catch (ArgumentException e)
            {
                throw new InvalidOperationException($"cloth setting '{source}': {e.Message}", e);
            }
        }

        private static void CheckUniqueIds(List<ClothPart> parts)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var part in parts)
            {
                if (!seen.Add(part.Id))
                {
                    throw new ArgumentException($"part id '{part.Id}' is used twice", nameof(parts));
                }
            }
        }
    }
}

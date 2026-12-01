using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth
{
    [CreateAssetMenu(fileName = "BoneSpringSetting", menuName = "Game Kit/Bone Spring Setting")]
    public sealed class BoneSpringSetting : ScriptableObject
    {
        [SerializeField]
        private BoneSpringSpec _spec = new BoneSpringSpec();

        [SerializeField, Tooltip("当てる ClothCollider の Id")]
        private string[] _colliderIds = Array.Empty<string>();

        public BoneSpringSpec Spec
        {
            get => _spec ??= new BoneSpringSpec();
            set => _spec = value ?? throw new ArgumentNullException(nameof(Spec));
        }

        public IReadOnlyList<string> ColliderIds => _colliderIds ?? Array.Empty<string>();

        public void SetColliderIds(IEnumerable<string> ids)
        {
            if (ids == null)
            {
                throw new ArgumentNullException(nameof(ids));
            }

            var list = new List<string>();
            foreach (var id in ids)
            {
                if (string.IsNullOrEmpty(id))
                {
                    throw new ArgumentException("a collider id is empty", nameof(ids));
                }

                list.Add(id);
            }

            _colliderIds = list.ToArray();
        }

        public bool Uses(string colliderId)
        {
            return !string.IsNullOrEmpty(colliderId) && Array.IndexOf(_colliderIds ?? Array.Empty<string>(), colliderId) >= 0;
        }

        // 見つからない Id は飛ばすので、外したコライダーがあっても揺れは止まらない。
        public void CollectShapes(IEnumerable<ClothCollider> colliders, List<ClothColliderShape> shapes)
        {
            if (colliders == null)
            {
                throw new ArgumentNullException(nameof(colliders));
            }

            if (shapes == null)
            {
                throw new ArgumentNullException(nameof(shapes));
            }

            shapes.Clear();
            foreach (var collider in colliders)
            {
                if (collider != null && collider.enabled && collider.gameObject.activeInHierarchy && Uses(collider.Id))
                {
                    shapes.Add(collider.GetWorldShape());
                }
            }
        }

        // Inspector で入った値は setter を通らないので、計算を始める前にここでまとめて見る。
        public void Validate()
        {
            var source = string.IsNullOrEmpty(name) ? "(unnamed bone spring setting)" : name;
            try
            {
                Spec.Validate();
                foreach (var id in ColliderIds)
                {
                    if (string.IsNullOrEmpty(id))
                    {
                        throw new ArgumentException("a collider id is empty", nameof(ColliderIds));
                    }
                }
            }
            catch (ArgumentException e)
            {
                throw new InvalidOperationException($"bone spring setting '{source}': {e.Message}", e);
            }
        }
    }
}

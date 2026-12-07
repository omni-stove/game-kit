using System;
using System.Collections.Generic;
using GameKit.World;
using UnityEngine;

namespace GameKit.Editor
{
    // 番号はサーバーが同じ並びで数え直せるよう、有効・無効を問わずシーンの並び順で振る。
    public sealed class RigidbodyColliderGroups
    {
        private readonly Dictionary<Rigidbody, int> _bodies = new Dictionary<Rigidbody, int>();

        public RigidbodyColliderGroups(IReadOnlyList<GameObject> roots)
        {
            if (roots == null)
            {
                throw new ArgumentNullException(nameof(roots));
            }

            foreach (var root in roots)
            {
                if (root == null)
                {
                    continue;
                }

                foreach (var body in root.GetComponentsInChildren<Rigidbody>(true))
                {
                    _bodies.Add(body, _bodies.Count);
                }
            }
        }

        public int Count => _bodies.Count;

        public int GroupOf(Collider collider)
        {
            if (collider == null)
            {
                throw new ArgumentNullException(nameof(collider));
            }

            var body = collider.GetComponentInParent<Rigidbody>(true);
            return body != null && _bodies.TryGetValue(body, out var index) ? MapColliderGroups.Body(index) : MapColliderGroups.Static;
        }
    }
}

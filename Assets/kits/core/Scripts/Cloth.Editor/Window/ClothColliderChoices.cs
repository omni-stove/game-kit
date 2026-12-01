using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth.Editor
{
    public readonly struct ClothColliderChoice
    {
        public ClothColliderChoice(string id, bool used, bool inScene)
        {
            Id = id;
            Used = used;
            InScene = inScene;
        }

        public string Id { get; }

        public bool Used { get; }

        public bool InScene { get; }
    }

    public static class ClothColliderChoices
    {
        // 別のシーンに置いたコライダーを指す Id も消さずに選べるよう、シーンに無い使用中の Id も後ろに並べる。
        public static IReadOnlyList<ClothColliderChoice> Build(IEnumerable<string> sceneIds, IEnumerable<string> usedIds)
        {
            var used = new List<string>();
            foreach (var id in usedIds ?? Array.Empty<string>())
            {
                if (!string.IsNullOrEmpty(id) && !used.Contains(id))
                {
                    used.Add(id);
                }
            }

            var scene = new List<string>();
            foreach (var id in sceneIds ?? Array.Empty<string>())
            {
                if (!string.IsNullOrEmpty(id) && !scene.Contains(id))
                {
                    scene.Add(id);
                }
            }

            scene.Sort(StringComparer.Ordinal);
            var choices = new List<ClothColliderChoice>();
            foreach (var id in scene)
            {
                choices.Add(new ClothColliderChoice(id, used.Contains(id), true));
            }

            foreach (var id in used)
            {
                if (!scene.Contains(id))
                {
                    choices.Add(new ClothColliderChoice(id, true, false));
                }
            }

            return choices;
        }

        public static string[] Toggle(IEnumerable<string> usedIds, string id, bool use)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("a collider id is empty", nameof(id));
            }

            var list = new List<string>();
            foreach (var existing in usedIds ?? Array.Empty<string>())
            {
                if (existing != id)
                {
                    list.Add(existing);
                }
            }

            if (use)
            {
                list.Add(id);
            }

            return list.ToArray();
        }

        public static IReadOnlyList<string> SceneIds()
        {
            var ids = new List<string>();
            foreach (var collider in UnityEngine.Object.FindObjectsByType<ClothCollider>(FindObjectsInactive.Include))
            {
                if (collider != null && !string.IsNullOrEmpty(collider.Id))
                {
                    ids.Add(collider.Id);
                }
            }

            return ids;
        }
    }
}

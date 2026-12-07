using System;
using System.Collections.Generic;
using GameKit.Navigation;
using GameKit.Navigation.Editor;
using GameKit.Runtime;
using Unity.AI.Navigation;
using UnityEngine.SceneManagement;
using SceneLadder = Shooter.Runtime.Traversal.Ladder;

namespace Shooter.Editor
{
    // はしごは Play 中に NavMesh.AddLink で上り下りのリンクを張るので、焼いた NavMesh には残らない。書き出す NavMesh には同じ端で載せる。
    public sealed class LadderNavMeshLinks : INavMeshLinkSource
    {
        public int Order => 0;

        public bool TryGetKind(NavMeshLink link, out NavLinkKind kind)
        {
            if (link == null)
            {
                throw new ArgumentNullException(nameof(link));
            }

            kind = NavLinkKind.Ladder;
            return link.GetComponentInParent<SceneLadder>(true) != null;
        }

        public void CollectLinks(Scene scene, float agentRadius, ICollection<NavLink> links)
        {
            if (links == null)
            {
                throw new ArgumentNullException(nameof(links));
            }

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var ladder in root.GetComponentsInChildren<SceneLadder>(true))
                {
                    if (!ladder.isActiveAndEnabled || !ladder.CreatesNavMeshLinks || !ladder.TryGetLinkEnds(agentRadius, out var bottom, out var top))
                    {
                        continue;
                    }

                    links.Add(new NavLink(bottom.ToNumerics(), top.ToNumerics(), true, 0, NavLinkKind.Ladder));
                }
            }
        }
    }
}

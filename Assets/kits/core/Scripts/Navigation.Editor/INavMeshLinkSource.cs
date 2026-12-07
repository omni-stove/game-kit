using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine.SceneManagement;

namespace GameKit.Navigation.Editor
{
    // NavMeshExporter は ExtensionPoints.CreateAll で見つけるので、実装は public な具象クラスにして引数なしのコンストラクターを持たせる。
    // NavMeshLink のほかにキットの部品 (はしごなど) が Play 中に張るリンクを、書き出す NavMesh にも載せる。
    public interface INavMeshLinkSource
    {
        int Order { get; }

        // シーンに置いた NavMeshLink がこの部品のものなら、その種類を返す。
        bool TryGetKind(NavMeshLink link, out NavLinkKind kind);

        void CollectLinks(Scene scene, float agentRadius, ICollection<NavLink> links);
    }
}

using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    [CreateAssetMenu(fileName = "DeployShield", menuName = "Shooter/Abilities/Deploy Shield")]
    public sealed class ShieldDeployDefinition : DeployAbilityDefinition
    {
        public const string PlateName = "Plate";

        protected override GameObject CreatePlaceholder(DeploySpec spec)
        {
            return CreateBox(Id, spec, true, PlateName);
        }

        // 敵が盾に向かって歩き続けないよう、NavMesh に穴を開けて避けさせる。隠れ場所 (CoverPoint) にはしない。
        protected override void Configure(GameObject placed, DeploySpec spec)
        {
            CarveNavMesh(placed, spec);
        }
    }
}

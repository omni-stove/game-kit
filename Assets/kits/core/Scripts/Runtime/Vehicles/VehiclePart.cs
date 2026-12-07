using UnityEngine;

namespace GameKit.Runtime
{
    // 部位の倍率を決まった種類の当たり所に寄せないのは、エンジンや燃料のような部位が乗り物ごとに違い、決まった種類に収まらないため。
    // 当たり判定はジャンルが持つので、ここでは部位の Id だけを置き、倍率は Vehicle が耐久の受け手 (IVehicleHull) へ渡す。
    [DisallowMultipleComponent]
    public sealed class VehiclePart : MonoBehaviour
    {
        [SerializeField, Tooltip("乗り物の部位の Id (VehicleDefinition の部位)。この GameObject と子のコライダーへの命中に、その部位の倍率を掛ける")]
        private string _partId = string.Empty;

        public string PartId
        {
            get => _partId;
            set => _partId = value ?? string.Empty;
        }
    }
}

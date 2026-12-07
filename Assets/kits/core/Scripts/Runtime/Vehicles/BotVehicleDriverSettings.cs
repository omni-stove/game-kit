using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 乗り物のアセット (VehicleDefinition) に入れず別のアセットにするのは、同じ乗り物を人と Bot が乗り換えて使い、代わりの運転手の大きさだけを Bot ごとに変えられるようにするため。
    [CreateAssetMenu(fileName = "BotVehicleDriver", menuName = "GameKit/Bot Vehicle Driver Settings")]
    public sealed class BotVehicleDriverSettings : ScriptableObject
    {
        public const float DefaultStandInClearanceRadius = 0.4f;
        public const float DefaultStandInClearanceHeight = 1.8f;

        [Header("代わりの運転手")]
        [SerializeField, Min(0.01f), Tooltip("Bot が自分で運転席に座るときの、運転手の半径 (m)。降りる場所の空きを測るのに使う")]
        private float _standInClearanceRadius = DefaultStandInClearanceRadius;

        [SerializeField, Min(0.01f), Tooltip("Bot が自分で運転席に座るときの、運転手の背の高さ (m)。降りる場所の空きを測るのに使う")]
        private float _standInClearanceHeight = DefaultStandInClearanceHeight;

        public float StandInClearanceRadius
        {
            get => _standInClearanceRadius;
            set => _standInClearanceRadius = SpecGuard.PositiveFinite(value, nameof(value));
        }

        public float StandInClearanceHeight
        {
            get => _standInClearanceHeight;
            set => _standInClearanceHeight = SpecGuard.PositiveFinite(value, nameof(value));
        }
    }
}

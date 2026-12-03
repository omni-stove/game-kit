using GameKit.Runtime;
using UnityEngine;

namespace Shooter.Runtime
{
    [CreateAssetMenu(fileName = "CharacterLookSettings", menuName = "Shooter/Character Look Settings")]
    public sealed class CharacterLookSettings : ScriptableObject
    {
        public const string ResourcePath = PresentationCatalog.ResourceFolder + "/CharacterLookSettings";

        public const float DefaultWeaponHeldWeight = 0.5f;
        public const float DefaultAimWeight = 0f;

        [SerializeField, Tooltip("人型のリグに、注視点を見る部品 (CharacterLook) を自動で付けるか。付けても、注視点を渡すまで何も動かさない")]
        private bool _attachToCharacters;

        [SerializeField, Tooltip("角度・速さ・配分の調整値。空なら既定値")]
        private HumanLookSettings _look;

        [SerializeField, Range(0f, 1f), Tooltip("武器を両手で持っている (CharacterWeaponHold) 間の重み。武器の上下の狙いは、この上に重なる")]
        private float _weaponHeldWeight = DefaultWeaponHeldWeight;

        [SerializeField, Range(0f, 1f), Tooltip("武器で狙っている間の重み")]
        private float _aimWeight = DefaultAimWeight;

        public bool AttachToCharacters
        {
            get => _attachToCharacters;
            set => _attachToCharacters = value;
        }

        public HumanLookSettings Look
        {
            get => _look;
            set => _look = value;
        }

        public float WeaponHeldWeight
        {
            get => _weaponHeldWeight;
            set => _weaponHeldWeight = value;
        }

        public float AimWeight
        {
            get => _aimWeight;
            set => _aimWeight = value;
        }

        public static CharacterLookSettings Load()
        {
            var fromContent = GameContent.Pick(c => c.CharacterLook);
            return fromContent != null ? fromContent : Resources.Load<CharacterLookSettings>(ResourcePath);
        }
    }
}

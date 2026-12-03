using GameKit.Runtime;
using UnityEngine;

namespace Shooter.Runtime
{
    [CreateAssetMenu(fileName = "CharacterHandContactSettings", menuName = "Shooter/Character Hand Contact Settings")]
    public sealed class CharacterHandContactSettings : ScriptableObject
    {
        public const string ResourcePath = PresentationCatalog.ResourceFolder + "/CharacterHandContactSettings";

        public const float DefaultLedgeHandSpacing = 0.5f;
        public const float DefaultLadderHandSpacing = 0.35f;
        public const float DefaultLadderHandHeight = 1.5f;

        public const float DefaultAnkleMeters = 0.1f;

        public static readonly Vector3 DefaultKnee = new Vector3(0f, 0.5f, 1f);
        public static readonly Vector3 DefaultElbow = new Vector3(0.6f, -0.8f, -0.2f);

        [SerializeField, Tooltip("人型のリグに、はしごや縁へ手を合わせる部品 (CharacterHandContact) を自動で付けるか")]
        private bool _attachToCharacters;

        [SerializeField, Tooltip("手の出入りと移る速さの調整値。空なら既定値")]
        private HandContactSettings _contact;

        [SerializeField, Tooltip("腕の IK の調整値。空なら既定値")]
        private HumanArmSettings _arms;

        [SerializeField, Tooltip("右肘を向ける側。肩から見た体の右・上・前。左は左右を返す")]
        private Vector3 _elbow = DefaultElbow;

        [SerializeField, Tooltip("縁にぶら下がっている間、両手を縁に合わせるか")]
        private bool _usesLedges = true;

        [SerializeField, Min(0f), Tooltip("縁に掛ける両手の間隔 (m)")]
        private float _ledgeHandSpacing = DefaultLedgeHandSpacing;

        [SerializeField, Tooltip("はしごの間、両手を横木に合わせるか。横木の間隔 (Ladder の Rung Spacing) が 0 のはしごでは合わせない")]
        private bool _usesLadders = true;

        [SerializeField, Min(0f), Tooltip("横木を握る両手の間隔 (m)。はしごの幅より広ければ幅に収める")]
        private float _ladderHandSpacing = DefaultLadderHandSpacing;

        [SerializeField, Min(0f), Tooltip("足元から見た、握る横木を選ぶ高さ (m)")]
        private float _ladderHandHeight = DefaultLadderHandHeight;

        [SerializeField, Tooltip("乗り物と固定銃の座席で、座席の握る点と足を置く点に手足を合わせるか")]
        private bool _usesSeats = true;

        [SerializeField, Tooltip("膝を向ける側。腿の付け根から見た体の右・上・前")]
        private Vector3 _knee = DefaultKnee;

        [SerializeField, Min(0f), Tooltip("足の裏から足首の骨までの高さ (m)")]
        private float _ankleMeters = DefaultAnkleMeters;

        public bool AttachToCharacters
        {
            get => _attachToCharacters;
            set => _attachToCharacters = value;
        }

        public HandContactSettings Contact
        {
            get => _contact;
            set => _contact = value;
        }

        public HumanArmSettings Arms
        {
            get => _arms;
            set => _arms = value;
        }

        public Vector3 Elbow
        {
            get => _elbow;
            set => _elbow = value;
        }

        public bool UsesLedges
        {
            get => _usesLedges;
            set => _usesLedges = value;
        }

        public float LedgeHandSpacing
        {
            get => _ledgeHandSpacing;
            set => _ledgeHandSpacing = value;
        }

        public bool UsesLadders
        {
            get => _usesLadders;
            set => _usesLadders = value;
        }

        public float LadderHandSpacing
        {
            get => _ladderHandSpacing;
            set => _ladderHandSpacing = value;
        }

        public float LadderHandHeight
        {
            get => _ladderHandHeight;
            set => _ladderHandHeight = value;
        }

        public bool UsesSeats
        {
            get => _usesSeats;
            set => _usesSeats = value;
        }

        public Vector3 Knee
        {
            get => _knee;
            set => _knee = value;
        }

        public float AnkleMeters
        {
            get => _ankleMeters;
            set => _ankleMeters = value;
        }

        public static CharacterHandContactSettings Load()
        {
            var fromContent = GameContent.Pick(c => c.CharacterHandContact);
            return fromContent != null ? fromContent : Resources.Load<CharacterHandContactSettings>(ResourcePath);
        }
    }
}

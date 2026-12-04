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
        public const float DefaultLadderFootSpacing = 0.25f;
        public const float DefaultLadderFootHeight = 0.25f;

        public const float DefaultCoverHandSpacing = 0.5f;
        public const float DefaultCoverHandHeight = 1.25f;
        public const float DefaultCoverLowHandHeight = 0.75f;
        public const float DefaultCoverTopMargin = 0.12f;
        public const float DefaultCoverPalmGap = 0.02f;
        public const float DefaultCoverFingerCurlDegrees = 5f;
        public const float DefaultCoverMaxAngleDegrees = 60f;
        public const float DefaultAnkleMeters = 0.1f;
        public const float DefaultInteractTouchSeconds = CharacterReach.DefaultTouchSeconds;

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

        [SerializeField, Tooltip("はしごの間、両足を横木に載せるか。手を横木に合わせない (Uses Ladders がオフ) ときや、横木の間隔が 0 のはしごでは載せない")]
        private bool _usesLadderFeet = true;

        [SerializeField, Min(0f), Tooltip("横木に載せる両足の間隔 (m)。はしごの幅より広ければ幅に収める")]
        private float _ladderFootSpacing = DefaultLadderFootSpacing;

        [SerializeField, Min(0f), Tooltip("足元から見た、踏む横木を選ぶ高さ (m)")]
        private float _ladderFootHeight = DefaultLadderFootHeight;

        [SerializeField, Tooltip("乗り物と固定銃の座席で、座席の握る点と足を置く点に手足を合わせるか")]
        private bool _usesSeats = true;

        [SerializeField, Tooltip("膝を向ける側。腿の付け根から見た体の右・上・前")]
        private Vector3 _knee = DefaultKnee;

        [SerializeField, Min(0f), Tooltip("足の裏から足首の骨までの高さ (m)")]
        private float _ankleMeters = DefaultAnkleMeters;

        [SerializeField, Tooltip("遮蔽に付いている間、武器で塞がっていない手を壁につくか")]
        private bool _usesCover;

        [SerializeField, Min(0f), Tooltip("壁につく両手の間隔 (m)")]
        private float _coverHandSpacing = DefaultCoverHandSpacing;

        [SerializeField, Min(0f), Tooltip("立っている遮蔽で壁に手をつく、足元からの高さ (m)")]
        private float _coverHandHeight = DefaultCoverHandHeight;

        [SerializeField, Min(0f), Tooltip("しゃがむ遮蔽で壁に手をつく、足元からの高さ (m)")]
        private float _coverLowHandHeight = DefaultCoverLowHandHeight;

        [SerializeField, Min(0f), Tooltip("壁の上端から手のひらまでに空ける長さ (m)")]
        private float _coverTopMargin = DefaultCoverTopMargin;

        [SerializeField, Min(0f), Tooltip("壁の面から手の骨までに空ける長さ (m)")]
        private float _coverPalmGap = DefaultCoverPalmGap;

        [SerializeField, Range(0f, 90f), Tooltip("壁についた指の、節ごとに曲げる角度 (度)")]
        private float _coverFingerCurlDegrees = DefaultCoverFingerCurlDegrees;

        [SerializeField, Range(0f, 90f), Tooltip("体の前が壁からこの角度 (度) より外れたら手を離す")]
        private float _coverMaxAngleDegrees = DefaultCoverMaxAngleDegrees;

        [SerializeField, Tooltip("握る点 (HandGripPoint) のある扉・レバー・拾う物を操作したとき、空いている手をそこへ伸ばすか")]
        private bool _reachesInteractables = true;

        [SerializeField, Min(0f), Tooltip("レバーや拾う物へ手を伸ばしておく秒数。押し続ける扉には、押している間ずっと伸ばす")]
        private float _interactTouchSeconds = DefaultInteractTouchSeconds;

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

        public bool UsesLadderFeet
        {
            get => _usesLadderFeet;
            set => _usesLadderFeet = value;
        }

        public float LadderFootSpacing
        {
            get => _ladderFootSpacing;
            set => _ladderFootSpacing = value;
        }

        public float LadderFootHeight
        {
            get => _ladderFootHeight;
            set => _ladderFootHeight = value;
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

        public bool UsesCover
        {
            get => _usesCover;
            set => _usesCover = value;
        }

        public float CoverHandSpacing
        {
            get => _coverHandSpacing;
            set => _coverHandSpacing = value;
        }

        public float CoverHandHeight
        {
            get => _coverHandHeight;
            set => _coverHandHeight = value;
        }

        public float CoverLowHandHeight
        {
            get => _coverLowHandHeight;
            set => _coverLowHandHeight = value;
        }

        public float CoverTopMargin
        {
            get => _coverTopMargin;
            set => _coverTopMargin = value;
        }

        public float CoverPalmGap
        {
            get => _coverPalmGap;
            set => _coverPalmGap = value;
        }

        public float CoverFingerCurlDegrees
        {
            get => _coverFingerCurlDegrees;
            set => _coverFingerCurlDegrees = value;
        }

        public float CoverMaxAngleDegrees
        {
            get => _coverMaxAngleDegrees;
            set => _coverMaxAngleDegrees = value;
        }

        public bool ReachesInteractables
        {
            get => _reachesInteractables;
            set => _reachesInteractables = value;
        }

        public float InteractTouchSeconds
        {
            get => _interactTouchSeconds;
            set => _interactTouchSeconds = value;
        }

        public static CharacterHandContactSettings Load()
        {
            var fromContent = GameContent.Pick(c => c.CharacterHandContact);
            return fromContent != null ? fromContent : Resources.Load<CharacterHandContactSettings>(ResourcePath);
        }
    }
}

using GameKit.Runtime;
using UnityEngine;

namespace Shooter.Runtime
{
    [CreateAssetMenu(fileName = "CharacterHitRecoilSettings", menuName = "Shooter/Character Hit Recoil Settings")]
    public sealed class CharacterHitRecoilSettings : ScriptableObject
    {
        public const string ResourcePath = PresentationCatalog.ResourceFolder + "/CharacterHitRecoilSettings";

        public const float DefaultDegreesPerDamage = 0.35f;
        public const float DefaultMaxHitDegrees = 14f;
        public const float DefaultHeadShare = 0.4f;
        public const float DefaultHeadHitTorsoShare = 0.3f;
        public const float DefaultStaggerWeight = 0.4f;

        [SerializeField, Tooltip("人型のリグに、撃たれた向きへ胴と頭を傾ける部品 (CharacterHitRecoil) を自動で付けるか")]
        private bool _attachToCharacters;

        [SerializeField, Tooltip("戻る速さと上限の調整値。空なら既定値")]
        private HumanRecoilSettings _recoil;

        [SerializeField, Min(0f), Tooltip("ダメージ 1 あたりに傾く角度 (度)")]
        private float _degreesPerDamage = DefaultDegreesPerDamage;

        [SerializeField, Range(0f, 90f), Tooltip("1 回の被弾で傾く角度の上限 (度)")]
        private float _maxHitDegrees = DefaultMaxHitDegrees;

        [SerializeField, Range(0f, 1f), Tooltip("頭以外への被弾で、胴の傾きに足して頭を傾ける割合")]
        private float _headShare = DefaultHeadShare;

        [SerializeField, Range(0f, 1f), Tooltip("頭への被弾で、頭の傾きに対して胴を傾ける割合")]
        private float _headHitTorsoShare = DefaultHeadHitTorsoShare;

        [SerializeField, Range(0f, 1f), Tooltip("怯みの動き (Stagger) が出ている間の重み")]
        private float _staggerWeight = DefaultStaggerWeight;

        public bool AttachToCharacters
        {
            get => _attachToCharacters;
            set => _attachToCharacters = value;
        }

        public HumanRecoilSettings Recoil
        {
            get => _recoil;
            set => _recoil = value;
        }

        public float DegreesPerDamage
        {
            get => _degreesPerDamage;
            set => _degreesPerDamage = value;
        }

        public float MaxHitDegrees
        {
            get => _maxHitDegrees;
            set => _maxHitDegrees = value;
        }

        public float HeadShare
        {
            get => _headShare;
            set => _headShare = value;
        }

        public float HeadHitTorsoShare
        {
            get => _headHitTorsoShare;
            set => _headHitTorsoShare = value;
        }

        public float StaggerWeight
        {
            get => _staggerWeight;
            set => _staggerWeight = value;
        }

        public static CharacterHitRecoilSettings Load()
        {
            var fromContent = GameContent.Pick(c => c.CharacterHitRecoil);
            return fromContent != null ? fromContent : Resources.Load<CharacterHitRecoilSettings>(ResourcePath);
        }

        public float DegreesFor(int damage)
        {
            return Mathf.Min(_maxHitDegrees, Mathf.Max(0, damage) * _degreesPerDamage);
        }
    }
}

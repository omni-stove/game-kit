using System;
using System.Collections.Generic;
using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    [CreateAssetMenu(fileName = "CharacterWeaponHoldSettings", menuName = "Shooter/Character Weapon Hold Settings")]
    public sealed class CharacterWeaponHoldSettings : ScriptableObject
    {
        public const string ResourcePath = PresentationCatalog.ResourceFolder + "/CharacterWeaponHoldSettings";

        public const float DefaultBlendSeconds = 0.15f;
        public const float DefaultSupportFraction = 0.5f;
        public const float DefaultSupportDrop = 0.05f;
        public const float DefaultMinSupportForward = 0.1f;
        public const float DefaultEyeAboveHeadBone = 0.06f;
        public const float DefaultTorsoPitchShare = 0.5f;
        public const float DefaultTorsoPitchUpShare = 0.3f;
        public const float DefaultHeadPitchShare = 0.3f;
        public const float DefaultPitchSharpness = 14f;
        public const float DefaultLoweredHeight = -0.3f;
        public const float DefaultRaisedHeight = -0.1f;
        public const float DefaultSwayPositionShare = 0f;
        public const float DefaultSwayRotationShare = 0f;
        public const float DefaultSwayAimShare = 0.3f;
        public const float DefaultSwayMaxMeters = 0.05f;
        public const float DefaultSwayMaxDegrees = 8f;
        public const float DefaultSwaySharpness = 3f;
        public const float DefaultWallProbeRadius = 0.03f;
        public const float DefaultWallProbeBeyondMuzzle = 0.1f;

        public static readonly Vector3 DefaultReloadHip = new Vector3(-0.15f, -0.05f, 0.05f);
        public static readonly Vector3 DefaultMagazine = new Vector3(0f, -0.1f, 0.1f);

        public static readonly Vector3 DefaultGripFromAnchor = new Vector3(0f, -0.06f, -0.06f);
        public static readonly Vector3 DefaultMuzzle = new Vector3(0f, 0f, 0.3f);
        public static readonly Vector3 DefaultRightElbow = new Vector3(0.7f, -0.7f, -0.2f);
        public static readonly Vector3 DefaultLeftElbow = new Vector3(-0.5f, -0.8f, 0.1f);
        public static readonly Vector3 DefaultLeftElbowUnder = new Vector3(0.35f, -0.9f, 0.1f);

        [SerializeField, Tooltip("プレイヤーと敵の人型のリグに、武器を持たせる部品 (CharacterWeaponHold) を自動で付けるか。ゲームが自前の部品で持たせるならオフのままにする")]
        private bool _attachToCharacters;

        [SerializeField, Tooltip("腕の IK の調整値。空なら既定値")]
        private HumanArmSettings _arms;

        [SerializeField, Min(0f), Tooltip("手を添える・離すのにかける秒数")]
        private float _blendSeconds = DefaultBlendSeconds;

        [Header("銃の置き場")]
        [SerializeField, Tooltip("キットの体の銃の原点 (箱の中心) から見た、握りの位置 (m)")]
        private Vector3 _gripFromAnchor = DefaultGripFromAnchor;

        [SerializeField, Tooltip("頭の骨から目までの高さ (m)。照準がこれより上に来る銃は下げる")]
        private float _eyeAboveHeadBone = DefaultEyeAboveHeadBone;

        [SerializeField, Tooltip("握りが肩からこの高さ (m) 以下なら腰だめとみなす")]
        private float _loweredHeight = DefaultLoweredHeight;

        [SerializeField, Tooltip("握りが肩からこの高さ (m) 以上なら顔の高さの構えとみなす")]
        private float _raisedHeight = DefaultRaisedHeight;

        [Header("上下の狙い")]
        [SerializeField, Range(0f, 1f), Tooltip("下への狙いのうち、胴を傾ける割合")]
        private float _torsoPitchShare = DefaultTorsoPitchShare;

        [SerializeField, Range(0f, 1f), Tooltip("上への狙いのうち、胴を反らす割合")]
        private float _torsoPitchUpShare = DefaultTorsoPitchUpShare;

        [SerializeField, Range(0f, 1f), Tooltip("上下の狙いのうち、胴の傾きに足して頭を傾ける割合")]
        private float _headPitchShare = DefaultHeadPitchShare;

        [SerializeField, Min(0.01f), Tooltip("上下の狙いへ胴を寄せる速さ (1/秒)。大きいほど速い")]
        private float _pitchSharpness = DefaultPitchSharpness;

        [Header("歩きや走りの揺れ")]
        [SerializeField, Range(0f, 1f), Tooltip("胸の骨の揺れのうち、銃の位置に足す割合。0 なら揺らさない")]
        private float _swayPositionShare = DefaultSwayPositionShare;

        [SerializeField, Range(0f, 1f), Tooltip("胸の骨の揺れのうち、銃の向きに足す割合。0 なら揺らさない")]
        private float _swayRotationShare = DefaultSwayRotationShare;

        [SerializeField, Range(0f, 1f), Tooltip("覗き込み中に残す揺れの割合")]
        private float _swayAimShare = DefaultSwayAimShare;

        [SerializeField, Min(0f), Tooltip("揺れで銃を動かす上限 (m)")]
        private float _swayMaxMeters = DefaultSwayMaxMeters;

        [SerializeField, Range(0f, 90f), Tooltip("揺れで銃を回す上限 (度)")]
        private float _swayMaxDegrees = DefaultSwayMaxDegrees;

        [SerializeField, Min(0.01f), Tooltip("揺れの中心を今の姿勢へ寄せる速さ (1/秒)。大きいほど、ゆっくりした動きを揺れとみなさない")]
        private float _swaySharpness = DefaultSwaySharpness;

        [Header("腕")]
        [SerializeField, Tooltip("右肘を向ける側。肩から見た体の右・上・前")]
        private Vector3 _rightElbow = DefaultRightElbow;

        [SerializeField, Tooltip("左肘を向ける側。肩から見た体の右・上・前")]
        private Vector3 _leftElbow = DefaultLeftElbow;

        [SerializeField, Tooltip("左肘を銃の下へ入れきったときに向ける側。肩から見た体の右・上・前")]
        private Vector3 _leftElbowUnder = DefaultLeftElbowUnder;

        [SerializeField, Tooltip("銃口の目印 (Socket_Muzzle) が無い武器で、銃口とみなす位置 (m)。武器モデルの根から見た右・上・前")]
        private Vector3 _defaultMuzzle = DefaultMuzzle;

        [SerializeField, Range(0f, 1f), Tooltip("左手の支点の目印 (Socket_Support) が無い武器で、添える位置の、握りから銃口までに対する割合")]
        private float _supportFraction = DefaultSupportFraction;

        [SerializeField, Tooltip("左手の支点の目印が無い武器で、添える位置を銃口の高さから下げる長さ (m)")]
        private float _supportDrop = DefaultSupportDrop;

        [SerializeField, Min(0f), Tooltip("左手が届かず支点を握りの側へずらしても、握りより前に残す長さ (m)")]
        private float _minSupportForward = DefaultMinSupportForward;

        [Header("リロードの左手")]
        [SerializeField, Tooltip("リロードの進みに合わせて、左手を弾倉・腰・弾倉・支える位置の順に動かすか")]
        private bool _reloadLeftHand = true;

        [SerializeField, Tooltip("弾倉の目印 (Socket_Magazine) が無い武器で、左手を運ぶ弾倉の位置 (m)。武器モデルの根から見た右・上・前")]
        private Vector3 _defaultMagazine = DefaultMagazine;

        [SerializeField, Tooltip("新しい弾倉を取り出す位置 (m)。腰の骨から見た体の右・上・前")]
        private Vector3 _reloadHip = DefaultReloadHip;

        [SerializeField, Range(0.01f, 0.99f), Tooltip("まとめて込めるリロードで、左手が弾倉に着く進み (0〜1)")]
        private float _reloadMagazineAt = ReloadHandSpec.DefaultMagazineAt;

        [SerializeField, Range(0.01f, 0.99f), Tooltip("まとめて込めるリロードで、左手が腰に着く進み (0〜1)。弾倉に着く進みより後にする")]
        private float _reloadHipAt = ReloadHandSpec.DefaultHipAt;

        [SerializeField, Range(0.01f, 0.99f), Tooltip("まとめて込めるリロードで、左手が弾倉へ戻り着く進み (0〜1)。腰に着く進みより後にする")]
        private float _reloadMagazineReturnAt = ReloadHandSpec.DefaultMagazineReturnAt;

        [SerializeField, Range(0.01f, 0.99f), Tooltip("1 発ずつ込めるリロードで、1 発の間に左手が腰に着く割合 (0〜1)")]
        private float _reloadRoundHipAt = ReloadHandSpec.DefaultRoundHipAt;

        [SerializeField, Range(0.01f, 0.99f), Tooltip("1 発ずつ込めるリロードで、1 発の間に左手が弾倉に着く割合 (0〜1)。腰に着く割合より後にする")]
        private float _reloadRoundMagazineAt = ReloadHandSpec.DefaultRoundMagazineAt;

        [SerializeField, Min(0f), Tooltip("リロードを中断したり始めたりしたときに、左手を今の位置から寄せ直す秒数")]
        private float _reloadReturnSeconds = ReloadHandSpec.DefaultReturnSeconds;

        [Header("壁際で銃を引く")]
        [SerializeField, Tooltip("銃口の先に壁があると、見える銃を手前へ引き、引き切っても足りなければ銃口を下げるか。照準と弾道は変えない")]
        private bool _wallRetract;

        [SerializeField, Tooltip("壁とみなすレイヤー")]
        private LayerMask _wallMask = Physics.DefaultRaycastLayers;

        [SerializeField, Min(0f), Tooltip("壁を探す球の半径 (m)。0 なら線で探す")]
        private float _wallProbeRadius = DefaultWallProbeRadius;

        [SerializeField, Min(0f), Tooltip("銃口より先へ壁を探す長さ (m)。壁との隙間より短いと、隙間を取り切れない")]
        private float _wallProbeBeyondMuzzle = DefaultWallProbeBeyondMuzzle;

        [SerializeField, Min(0f), Tooltip("銃を手前へ引く上限 (m)")]
        private float _wallMaxRetractMeters = WeaponRetractSpec.DefaultMaxRetractMeters;

        [SerializeField, Range(0f, 90f), Tooltip("引き切っても足りないときに、銃口を下げる上限 (度)")]
        private float _wallMaxLowerDegrees = WeaponRetractSpec.DefaultMaxLowerDegrees;

        [SerializeField, Min(0f), Tooltip("銃口と壁の間に残す隙間 (m)")]
        private float _wallMarginMeters = WeaponRetractSpec.DefaultWallMarginMeters;

        [SerializeField, Min(0f), Tooltip("引く量と下げる角度を寄せる秒数。0 ならその場で寄せ切る")]
        private float _wallBlendSeconds = WeaponRetractSpec.DefaultBlendSeconds;

        [Header("持ち方 (武器 Id、カテゴリ、既定の順に最初に見つかったものを使う)")]
        [SerializeField]
        private WeaponHoldPose _defaultPose = new WeaponHoldPose();

        [SerializeField]
        private List<CategoryPose> _categories = new List<CategoryPose> { new CategoryPose(WeaponCategory.Handgun, WeaponHoldPose.Handgun()) };

        [SerializeField]
        private List<WeaponPose> _weapons = new List<WeaponPose>();

        public bool AttachToCharacters
        {
            get => _attachToCharacters;
            set => _attachToCharacters = value;
        }

        public HumanArmSettings Arms
        {
            get => _arms;
            set => _arms = value;
        }

        public float BlendSeconds
        {
            get => _blendSeconds;
            set => _blendSeconds = value;
        }

        public Vector3 GripFromAnchor
        {
            get => _gripFromAnchor;
            set => _gripFromAnchor = value;
        }

        public float EyeAboveHeadBone
        {
            get => _eyeAboveHeadBone;
            set => _eyeAboveHeadBone = value;
        }

        public float LoweredHeight
        {
            get => _loweredHeight;
            set => _loweredHeight = value;
        }

        public float RaisedHeight
        {
            get => _raisedHeight;
            set => _raisedHeight = value;
        }

        public float TorsoPitchShare
        {
            get => _torsoPitchShare;
            set => _torsoPitchShare = value;
        }

        public float TorsoPitchUpShare
        {
            get => _torsoPitchUpShare;
            set => _torsoPitchUpShare = value;
        }

        public float HeadPitchShare
        {
            get => _headPitchShare;
            set => _headPitchShare = value;
        }

        public float PitchSharpness
        {
            get => _pitchSharpness;
            set => _pitchSharpness = value;
        }

        public float SwayPositionShare
        {
            get => _swayPositionShare;
            set => _swayPositionShare = value;
        }

        public float SwayRotationShare
        {
            get => _swayRotationShare;
            set => _swayRotationShare = value;
        }

        public float SwayAimShare
        {
            get => _swayAimShare;
            set => _swayAimShare = value;
        }

        public float SwayMaxMeters
        {
            get => _swayMaxMeters;
            set => _swayMaxMeters = value;
        }

        public float SwayMaxDegrees
        {
            get => _swayMaxDegrees;
            set => _swayMaxDegrees = value;
        }

        public float SwaySharpness
        {
            get => _swaySharpness;
            set => _swaySharpness = value;
        }

        public Vector3 RightElbow
        {
            get => _rightElbow;
            set => _rightElbow = value;
        }

        public Vector3 LeftElbow
        {
            get => _leftElbow;
            set => _leftElbow = value;
        }

        public Vector3 LeftElbowUnder
        {
            get => _leftElbowUnder;
            set => _leftElbowUnder = value;
        }

        public Vector3 Muzzle
        {
            get => _defaultMuzzle;
            set => _defaultMuzzle = value;
        }

        public float SupportFraction
        {
            get => _supportFraction;
            set => _supportFraction = value;
        }

        public float SupportDrop
        {
            get => _supportDrop;
            set => _supportDrop = value;
        }

        public float MinSupportForward
        {
            get => _minSupportForward;
            set => _minSupportForward = value;
        }

        public bool ReloadLeftHand
        {
            get => _reloadLeftHand;
            set => _reloadLeftHand = value;
        }

        public Vector3 Magazine
        {
            get => _defaultMagazine;
            set => _defaultMagazine = value;
        }

        public Vector3 ReloadHip
        {
            get => _reloadHip;
            set => _reloadHip = value;
        }

        public float ReloadMagazineAt
        {
            get => _reloadMagazineAt;
            set => _reloadMagazineAt = value;
        }

        public float ReloadHipAt
        {
            get => _reloadHipAt;
            set => _reloadHipAt = value;
        }

        public float ReloadMagazineReturnAt
        {
            get => _reloadMagazineReturnAt;
            set => _reloadMagazineReturnAt = value;
        }

        public float ReloadRoundHipAt
        {
            get => _reloadRoundHipAt;
            set => _reloadRoundHipAt = value;
        }

        public float ReloadRoundMagazineAt
        {
            get => _reloadRoundMagazineAt;
            set => _reloadRoundMagazineAt = value;
        }

        public float ReloadReturnSeconds
        {
            get => _reloadReturnSeconds;
            set => _reloadReturnSeconds = value;
        }

        public bool WallRetract
        {
            get => _wallRetract;
            set => _wallRetract = value;
        }

        public LayerMask WallMask
        {
            get => _wallMask;
            set => _wallMask = value;
        }

        public float WallProbeRadius
        {
            get => _wallProbeRadius;
            set => _wallProbeRadius = value;
        }

        public float WallProbeBeyondMuzzle
        {
            get => _wallProbeBeyondMuzzle;
            set => _wallProbeBeyondMuzzle = value;
        }

        public float WallMaxRetractMeters
        {
            get => _wallMaxRetractMeters;
            set => _wallMaxRetractMeters = value;
        }

        public float WallMaxLowerDegrees
        {
            get => _wallMaxLowerDegrees;
            set => _wallMaxLowerDegrees = value;
        }

        public float WallMarginMeters
        {
            get => _wallMarginMeters;
            set => _wallMarginMeters = value;
        }

        public float WallBlendSeconds
        {
            get => _wallBlendSeconds;
            set => _wallBlendSeconds = value;
        }

        public WeaponHoldPose DefaultPose
        {
            get => _defaultPose ??= new WeaponHoldPose();
            set => _defaultPose = value;
        }

        public ReloadHandSpec ToReloadHandSpec()
        {
            return new ReloadHandSpec(
                _reloadMagazineAt, _reloadHipAt, _reloadMagazineReturnAt, _reloadRoundHipAt, _reloadRoundMagazineAt, _reloadReturnSeconds);
        }

        public WeaponRetractSpec ToWeaponRetractSpec()
        {
            return new WeaponRetractSpec(_wallMaxRetractMeters, _wallMaxLowerDegrees, _wallMarginMeters, _wallBlendSeconds);
        }

        public static CharacterWeaponHoldSettings Load()
        {
            var fromContent = GameContent.Pick(c => c.CharacterWeaponHold);
            return fromContent != null ? fromContent : Resources.Load<CharacterWeaponHoldSettings>(ResourcePath);
        }

        public float TorsoShare(float pitchDegrees)
        {
            return pitchDegrees < 0f ? _torsoPitchUpShare : _torsoPitchShare;
        }

        public WeaponHoldPose PoseFor(string weaponId, WeaponCategory category)
        {
            foreach (var entry in _weapons)
            {
                if (entry?.Pose != null && !string.IsNullOrEmpty(weaponId) && string.Equals(entry.WeaponId, weaponId, StringComparison.Ordinal))
                {
                    return entry.Pose;
                }
            }

            foreach (var entry in _categories)
            {
                if (entry?.Pose != null && entry.Category == category)
                {
                    return entry.Pose;
                }
            }

            return DefaultPose;
        }

        public void SetWeapon(string weaponId, WeaponHoldPose pose)
        {
            if (string.IsNullOrEmpty(weaponId))
            {
                throw new ArgumentException("weapon id must not be empty", nameof(weaponId));
            }

            _weapons.RemoveAll(e => e == null || string.Equals(e.WeaponId, weaponId, StringComparison.Ordinal));
            if (pose != null)
            {
                _weapons.Add(new WeaponPose(weaponId, pose));
            }
        }

        public void SetCategory(WeaponCategory category, WeaponHoldPose pose)
        {
            _categories.RemoveAll(e => e == null || e.Category == category);
            if (pose != null)
            {
                _categories.Add(new CategoryPose(category, pose));
            }
        }

        [Serializable]
        private sealed class CategoryPose
        {
            [SerializeField]
            private WeaponCategory _category;

            [SerializeField]
            private WeaponHoldPose _pose = new WeaponHoldPose();

            public CategoryPose()
            {
            }

            public CategoryPose(WeaponCategory category, WeaponHoldPose pose)
            {
                _category = category;
                _pose = pose;
            }

            public WeaponCategory Category => _category;

            public WeaponHoldPose Pose => _pose;
        }

        [Serializable]
        private sealed class WeaponPose
        {
            [SerializeField, Tooltip("武器の Id (WeaponDefinition の Id と同じ値)")]
            private string _weaponId = string.Empty;

            [SerializeField]
            private WeaponHoldPose _pose = new WeaponHoldPose();

            public WeaponPose()
            {
            }

            public WeaponPose(string weaponId, WeaponHoldPose pose)
            {
                _weaponId = weaponId;
                _pose = pose;
            }

            public string WeaponId => _weaponId;

            public WeaponHoldPose Pose => _pose;
        }
    }
}

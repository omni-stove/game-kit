using System;
using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    [CreateAssetMenu(fileName = "CharacterFootPlacementSettings", menuName = "Shooter/Character Foot Placement Settings")]
    public sealed class CharacterFootPlacementSettings : ScriptableObject
    {
        public const string ResourcePath = PresentationCatalog.ResourceFolder + "/CharacterFootPlacementSettings";

        // 既定のリグ (CharacterRigBuilder の骨) の、リグの根からのパス。
        public const string DefaultPelvisPath = "Hips";
        public const string DefaultLeftUpperLegPath = DefaultPelvisPath + "/LeftThigh";
        public const string DefaultLeftLowerLegPath = DefaultLeftUpperLegPath + "/LeftShin";
        public const string DefaultLeftFootPath = DefaultLeftLowerLegPath + "/LeftFoot";
        public const string DefaultRightUpperLegPath = DefaultPelvisPath + "/RightThigh";
        public const string DefaultRightLowerLegPath = DefaultRightUpperLegPath + "/RightShin";
        public const string DefaultRightFootPath = DefaultRightLowerLegPath + "/RightFoot";

        // 地面に立って足を運ぶ姿勢だけに当てる。それ以外はクリップが足の置き場を決めるか、足が地面から離れる。
        public const float DefaultStandWeight = 1f;
        public const float DefaultWalkWeight = 1f;
        public const float DefaultRunWeight = 1f;
        public const float DefaultCrouchWeight = 1f;
        public const float DefaultAimWeight = 1f;
        public const float DefaultCoverWeight = 1f;
        public const float DefaultSlideWeight = 0f;
        public const float DefaultSwimWeight = 0f;
        public const float DefaultWallRunWeight = 0f;
        public const float DefaultParkourWeight = 0f;
        public const float DefaultDownedWeight = 0f;
        public const float DefaultDeadWeight = 0f;
        public const float DefaultRidingWeight = 0f;
        public const float DefaultEmoteWeight = 0f;
        public const float DefaultProneWeight = 0f;

        [SerializeField, Tooltip("足の接地と階段の着地点の調整値、地面のレイヤー、骨のパス。空なら既定の調整値と既定のリグの骨のパスで当てる")]
        private FootPlacementSettings _footPlacement;

        [SerializeField, Tooltip("人型のリグに、段差で腰の高さをなめらかに動かす部品 (CharacterStepSmoothing) を自動で付けるか。追う速さと遅れの上限は足の接地の設定 (FootPlacementSettings) で決める")]
        private bool _smoothStepHeight;

        [Header("姿勢ごとの重み")]
        [SerializeField, Range(0f, 1f), Tooltip("止まって立っている")]
        private float _standWeight = DefaultStandWeight;

        [SerializeField, Range(0f, 1f), Tooltip("歩いている")]
        private float _walkWeight = DefaultWalkWeight;

        [SerializeField, Range(0f, 1f), Tooltip("走っている")]
        private float _runWeight = DefaultRunWeight;

        [SerializeField, Range(0f, 1f), Tooltip("しゃがんでいる")]
        private float _crouchWeight = DefaultCrouchWeight;

        [SerializeField, Range(0f, 1f), Tooltip("構えている (しゃがんで構えるときも)")]
        private float _aimWeight = DefaultAimWeight;

        [SerializeField, Range(0f, 1f), Tooltip("カバーに付いている")]
        private float _coverWeight = DefaultCoverWeight;

        [SerializeField, Range(0f, 1f), Tooltip("スライディング中")]
        private float _slideWeight = DefaultSlideWeight;

        [SerializeField, Range(0f, 1f), Tooltip("泳いでいる")]
        private float _swimWeight = DefaultSwimWeight;

        [SerializeField, Range(0f, 1f), Tooltip("壁を走っている")]
        private float _wallRunWeight = DefaultWallRunWeight;

        [SerializeField, Range(0f, 1f), Tooltip("パルクールの動きの間")]
        private float _parkourWeight = DefaultParkourWeight;

        [SerializeField, Range(0f, 1f), Tooltip("ダウンしている")]
        private float _downedWeight = DefaultDownedWeight;

        [SerializeField, Range(0f, 1f), Tooltip("死んでいる")]
        private float _deadWeight = DefaultDeadWeight;

        [SerializeField, Range(0f, 1f), Tooltip("乗り物の座席に乗っている")]
        private float _ridingWeight = DefaultRidingWeight;

        [SerializeField, Range(0f, 1f), Tooltip("エモートを流している")]
        private float _emoteWeight = DefaultEmoteWeight;

        [SerializeField, Range(0f, 1f), Tooltip("伏せている")]
        private float _proneWeight = DefaultProneWeight;

        public FootPlacementSettings FootPlacement
        {
            get => _footPlacement;
            set => _footPlacement = value;
        }

        public bool SmoothStepHeight
        {
            get => _smoothStepHeight;
            set => _smoothStepHeight = value;
        }

        public static CharacterFootPlacementSettings Load()
        {
            var fromContent = GameContent.Pick(c => c.CharacterFootPlacement);
            return fromContent != null ? fromContent : Resources.Load<CharacterFootPlacementSettings>(ResourcePath);
        }

        // 呼んだ側が持ち主になり、要らなくなったら破棄する。
        public static FootPlacementSettings CreateDefaultFootPlacement()
        {
            var settings = CreateInstance<FootPlacementSettings>();
            settings.name = "DefaultCharacterFootPlacement";
            settings.hideFlags = HideFlags.DontSave;
            settings.PelvisPath = DefaultPelvisPath;
            settings.LeftUpperLegPath = DefaultLeftUpperLegPath;
            settings.LeftLowerLegPath = DefaultLeftLowerLegPath;
            settings.LeftFootPath = DefaultLeftFootPath;
            settings.RightUpperLegPath = DefaultRightUpperLegPath;
            settings.RightLowerLegPath = DefaultRightLowerLegPath;
            settings.RightFootPath = DefaultRightFootPath;
            return settings;
        }

        // 範囲の外の値は Inspector を通さずに入るので、IK が受け付ける 0〜1 に収め、数でなければ当てない。
        public float WeightFor(CharacterFootPose pose)
        {
            var weight = RawWeight(pose);
            return weight >= 0f ? Math.Min(weight, 1f) : 0f;
        }

        public void SetWeight(CharacterFootPose pose, float weight)
        {
            switch (pose)
            {
                case CharacterFootPose.Stand:
                    _standWeight = weight;
                    break;
                case CharacterFootPose.Walk:
                    _walkWeight = weight;
                    break;
                case CharacterFootPose.Run:
                    _runWeight = weight;
                    break;
                case CharacterFootPose.Crouch:
                    _crouchWeight = weight;
                    break;
                case CharacterFootPose.Aim:
                    _aimWeight = weight;
                    break;
                case CharacterFootPose.Cover:
                    _coverWeight = weight;
                    break;
                case CharacterFootPose.Slide:
                    _slideWeight = weight;
                    break;
                case CharacterFootPose.Swim:
                    _swimWeight = weight;
                    break;
                case CharacterFootPose.WallRun:
                    _wallRunWeight = weight;
                    break;
                case CharacterFootPose.Parkour:
                    _parkourWeight = weight;
                    break;
                case CharacterFootPose.Downed:
                    _downedWeight = weight;
                    break;
                case CharacterFootPose.Dead:
                    _deadWeight = weight;
                    break;
                case CharacterFootPose.Riding:
                    _ridingWeight = weight;
                    break;
                case CharacterFootPose.Emote:
                    _emoteWeight = weight;
                    break;
                case CharacterFootPose.Prone:
                    _proneWeight = weight;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(pose), pose, "pose is not a defined CharacterFootPose");
            }
        }

        private float RawWeight(CharacterFootPose pose)
        {
            switch (pose)
            {
                case CharacterFootPose.Stand:
                    return _standWeight;
                case CharacterFootPose.Walk:
                    return _walkWeight;
                case CharacterFootPose.Run:
                    return _runWeight;
                case CharacterFootPose.Crouch:
                    return _crouchWeight;
                case CharacterFootPose.Aim:
                    return _aimWeight;
                case CharacterFootPose.Cover:
                    return _coverWeight;
                case CharacterFootPose.Slide:
                    return _slideWeight;
                case CharacterFootPose.Swim:
                    return _swimWeight;
                case CharacterFootPose.WallRun:
                    return _wallRunWeight;
                case CharacterFootPose.Parkour:
                    return _parkourWeight;
                case CharacterFootPose.Downed:
                    return _downedWeight;
                case CharacterFootPose.Dead:
                    return _deadWeight;
                case CharacterFootPose.Riding:
                    return _ridingWeight;
                case CharacterFootPose.Emote:
                    return _emoteWeight;
                case CharacterFootPose.Prone:
                    return _proneWeight;
                default:
                    throw new ArgumentOutOfRangeException(nameof(pose), pose, "pose is not a defined CharacterFootPose");
            }
        }
    }
}

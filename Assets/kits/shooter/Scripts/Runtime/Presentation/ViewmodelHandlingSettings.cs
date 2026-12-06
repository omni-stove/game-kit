using System;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    [CreateAssetMenu(fileName = "ViewmodelHandlingSettings", menuName = "Shooter/Viewmodel Handling Settings")]
    public sealed class ViewmodelHandlingSettings : ScriptableObject
    {
        public const string ResourcePath = PresentationCatalog.ResourceFolder + "/ViewmodelHandlingSettings";

        // 引きすぎると、武器がカメラの近くで切れて見える。
        public const float DefaultWallMaxPullMeters = 0.3f;
        public const float DefaultWallMaxTiltDegrees = 70f;
        public const float DefaultWallProbeRadius = 0.04f;

        // 0 だと面に接してちらつく。
        public const float DefaultWallSkinMeters = 0.05f;
        public const float DefaultWallSharpness = 18f;

        public const float DefaultReloadDropMeters = 0.01f;
        public const float DefaultReloadPitchUpDegrees = 18f;
        public const float DefaultReloadRollRightDegrees = 35f;
        public const float DefaultReloadBumpMeters = 0.025f;
        public const float DefaultReloadSharpness = 14f;

        public const float DefaultMoveSwingMeters = 0.02f;
        public const float DefaultHoldSwingMeters = 0.05f;
        public const float DefaultMoveSwingYawDegrees = 4f;
        public const float DefaultHoldSwingYawDegrees = 9f;
        public const float DefaultSwingRollDegrees = 5f;
        public const float DefaultHoldRaiseSharpness = 9f;

        // 撃ち始めに銃口が横を向いて見えないよう、抱えるときより速く戻す。
        public const float DefaultHoldReturnSharpness = 22f;

        public static readonly Vector3 DefaultHoldEuler = new Vector3(-6f, -38f, 14f);
        public static readonly Vector3 DefaultHoldOffset = new Vector3(-0.03f, -0.05f, -0.02f);

        [Header("壁よけ")]
        [SerializeField, Tooltip("一人称の武器が壁や床にめり込まないよう、手前へ引いて先端を上げる部品 (ViewmodelWallClearance) を付けるか")]
        private bool _clearsWalls;

        [SerializeField, Min(0f), Tooltip("手前へ引ける上限 (m)。引ききれない分は先端を上げる")]
        private float _wallMaxPullMeters = DefaultWallMaxPullMeters;

        [SerializeField, Range(0f, 90f), Tooltip("先端を上げられる上限 (度)")]
        private float _wallMaxTiltDegrees = DefaultWallMaxTiltDegrees;

        [SerializeField, Min(0f), Tooltip("目から先端までを掃く球の半径 (m)。武器の太さ")]
        private float _wallProbeRadius = DefaultWallProbeRadius;

        [SerializeField, Min(0f), Tooltip("壁から離して止める隙間 (m)")]
        private float _wallSkinMeters = DefaultWallSkinMeters;

        [SerializeField, Min(0.01f), Tooltip("引きと上げを狙いへ寄せる速さ (1/秒)。大きいほど速い")]
        private float _wallSharpness = DefaultWallSharpness;

        [SerializeField, Tooltip("壁として当てるレイヤー。体 (SideMember) と自分は当てない")]
        private LayerMask _wallLayers = Physics.DefaultRaycastLayers;

        [Header("リロード")]
        [SerializeField, Tooltip("リロードの間、一人称の武器を握りを軸に傾けて下げる部品 (ViewmodelReloadPose) を付けるか。二丁持ちはキットが手ごとに下げるので触らない")]
        private bool _lowersOnReload;

        [SerializeField, Min(0f), Tooltip("崩しきったときに下げる長さ (m)")]
        private float _reloadDropMeters = DefaultReloadDropMeters;

        [SerializeField, Range(0f, 90f), Tooltip("崩しきったときに銃口を上げる角度 (度)")]
        private float _reloadPitchUpDegrees = DefaultReloadPitchUpDegrees;

        [SerializeField, Range(0f, 90f), Tooltip("崩しきったときに銃の上面を右へ倒し、弾倉を左手の側へ向ける角度 (度)")]
        private float _reloadRollRightDegrees = DefaultReloadRollRightDegrees;

        [SerializeField, Min(0f), Tooltip("弾倉を抜き差しする手が当たるたびに沈む長さ (m)")]
        private float _reloadBumpMeters = DefaultReloadBumpMeters;

        [SerializeField, Min(0.01f), Tooltip("崩しを狙いへ寄せる速さ (1/秒)。大きいほど速い")]
        private float _reloadSharpness = DefaultReloadSharpness;

        [SerializeField, Range(0f, 1f), Tooltip("構えを崩しきるまでと戻しきるまでに使う、リロード全体に対する割合")]
        private float _reloadEaseFraction = WeaponReloadPoseSpec.DefaultEaseFraction;

        [SerializeField, Range(0f, 1f), Tooltip("弾倉を抜く時点の、リロードの進み")]
        private float _magazineOutProgress = WeaponReloadPoseSpec.DefaultMagazineOutProgress;

        [SerializeField, Range(0f, 1f), Tooltip("弾倉を差す時点の、リロードの進み。抜く時点より後にする")]
        private float _magazineInProgress = WeaponReloadPoseSpec.DefaultMagazineInProgress;

        [SerializeField, Min(0.001f), Tooltip("手の当たり 1 回の、進みで測った片側の幅")]
        private float _bumpHalfWidth = WeaponReloadPoseSpec.DefaultBumpHalfWidth;

        [SerializeField, Min(0.001f), Tooltip("弾倉を引き抜いて手が離れきるまでと、差しに戻るときに使う、リロード全体に対する割合")]
        private float _yankFraction = WeaponReloadPoseSpec.DefaultYankFraction;

        [SerializeField, Range(0f, 1f), Tooltip("弾倉を差した手が銃を支え直し終える、リロードの進み。差す時点より後にする")]
        private float _regripProgress = WeaponReloadPoseSpec.DefaultRegripProgress;

        [Header("移動中の振りとダッシュの抱え")]
        [SerializeField, Tooltip("移動する間、一人称の武器を歩調に合わせて左右へ振り、ダッシュ中の銃を斜めに抱える部品 (ViewmodelRunHold) を付けるか")]
        private bool _swingsOnMove;

        [SerializeField, Min(0f), Tooltip("抱えていないときに左右へ振る片側の幅 (m)。キットの歩行の揺れに足す")]
        private float _moveSwingMeters = DefaultMoveSwingMeters;

        [SerializeField, Min(0f), Tooltip("抱えているときに左右へ振る片側の幅 (m)")]
        private float _holdSwingMeters = DefaultHoldSwingMeters;

        [SerializeField, Range(0f, 90f), Tooltip("抱えていないときに左右へ振る片側の向き (度)")]
        private float _moveSwingYawDegrees = DefaultMoveSwingYawDegrees;

        [SerializeField, Range(0f, 90f), Tooltip("抱えているときに左右へ振る片側の向き (度)")]
        private float _holdSwingYawDegrees = DefaultHoldSwingYawDegrees;

        [SerializeField, Range(0f, 90f), Tooltip("振りに合わせて銃を傾ける片側の角度 (度)")]
        private float _swingRollDegrees = DefaultSwingRollDegrees;

        [SerializeField, Tooltip("カメラから見た、抱えた銃の向き (度)")]
        private Vector3 _holdEuler = DefaultHoldEuler;

        [SerializeField, Tooltip("カメラから見た、抱えた銃をずらす量 (m)")]
        private Vector3 _holdOffset = DefaultHoldOffset;

        [SerializeField, Min(0.01f), Tooltip("抱えるときに寄せる速さ (1/秒)")]
        private float _holdRaiseSharpness = DefaultHoldRaiseSharpness;

        [SerializeField, Min(0.01f), Tooltip("構えに戻す速さ (1/秒)")]
        private float _holdReturnSharpness = DefaultHoldReturnSharpness;

        public bool ClearsWalls
        {
            get => _clearsWalls;
            set => _clearsWalls = value;
        }

        public float WallMaxPullMeters
        {
            get => _wallMaxPullMeters;
            set => _wallMaxPullMeters = value;
        }

        public float WallMaxTiltDegrees
        {
            get => _wallMaxTiltDegrees;
            set => _wallMaxTiltDegrees = value;
        }

        public float WallProbeRadius
        {
            get => _wallProbeRadius;
            set => _wallProbeRadius = value;
        }

        public float WallSkinMeters
        {
            get => _wallSkinMeters;
            set => _wallSkinMeters = value;
        }

        public float WallSharpness
        {
            get => _wallSharpness;
            set => _wallSharpness = value;
        }

        public LayerMask WallLayers
        {
            get => _wallLayers;
            set => _wallLayers = value;
        }

        public bool LowersOnReload
        {
            get => _lowersOnReload;
            set => _lowersOnReload = value;
        }

        public float ReloadDropMeters
        {
            get => _reloadDropMeters;
            set => _reloadDropMeters = value;
        }

        public float ReloadPitchUpDegrees
        {
            get => _reloadPitchUpDegrees;
            set => _reloadPitchUpDegrees = value;
        }

        public float ReloadRollRightDegrees
        {
            get => _reloadRollRightDegrees;
            set => _reloadRollRightDegrees = value;
        }

        public float ReloadBumpMeters
        {
            get => _reloadBumpMeters;
            set => _reloadBumpMeters = value;
        }

        public float ReloadSharpness
        {
            get => _reloadSharpness;
            set => _reloadSharpness = value;
        }

        public float ReloadEaseFraction
        {
            get => _reloadEaseFraction;
            set => _reloadEaseFraction = value;
        }

        public float MagazineOutProgress
        {
            get => _magazineOutProgress;
            set => _magazineOutProgress = value;
        }

        public float MagazineInProgress
        {
            get => _magazineInProgress;
            set => _magazineInProgress = value;
        }

        public float BumpHalfWidth
        {
            get => _bumpHalfWidth;
            set => _bumpHalfWidth = value;
        }

        public float YankFraction
        {
            get => _yankFraction;
            set => _yankFraction = value;
        }

        public float RegripProgress
        {
            get => _regripProgress;
            set => _regripProgress = value;
        }

        public bool SwingsOnMove
        {
            get => _swingsOnMove;
            set => _swingsOnMove = value;
        }

        public float MoveSwingMeters
        {
            get => _moveSwingMeters;
            set => _moveSwingMeters = value;
        }

        public float HoldSwingMeters
        {
            get => _holdSwingMeters;
            set => _holdSwingMeters = value;
        }

        public float MoveSwingYawDegrees
        {
            get => _moveSwingYawDegrees;
            set => _moveSwingYawDegrees = value;
        }

        public float HoldSwingYawDegrees
        {
            get => _holdSwingYawDegrees;
            set => _holdSwingYawDegrees = value;
        }

        public float SwingRollDegrees
        {
            get => _swingRollDegrees;
            set => _swingRollDegrees = value;
        }

        public Vector3 HoldEuler
        {
            get => _holdEuler;
            set => _holdEuler = value;
        }

        public Vector3 HoldOffset
        {
            get => _holdOffset;
            set => _holdOffset = value;
        }

        public float HoldRaiseSharpness
        {
            get => _holdRaiseSharpness;
            set => _holdRaiseSharpness = value;
        }

        public float HoldReturnSharpness
        {
            get => _holdReturnSharpness;
            set => _holdReturnSharpness = value;
        }

        public static ViewmodelHandlingSettings Load()
        {
            var fromContent = GameContent.Pick(c => c.ViewmodelHandling);
            return fromContent != null ? fromContent : Resources.Load<ViewmodelHandlingSettings>(ResourcePath);
        }

        public WeaponReloadPoseSpec ToReloadPoseSpec()
        {
            try
            {
                return new WeaponReloadPoseSpec(
                    _reloadEaseFraction, _magazineOutProgress, _magazineInProgress, _bumpHalfWidth, _yankFraction, _regripProgress);
            }
            catch (ArgumentOutOfRangeException e)
            {
                var source = string.IsNullOrEmpty(name) ? "(unnamed viewmodel handling settings)" : name;
                throw new InvalidOperationException($"viewmodel handling settings '{source}' are invalid: {e.Message}", e);
            }
        }
    }
}

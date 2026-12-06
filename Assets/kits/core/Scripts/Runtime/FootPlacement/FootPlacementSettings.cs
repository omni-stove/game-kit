using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 骨のパスはリグの根 (FootPlacementRig を付けた Transform) からの Transform.Find のパス。
    // 既定値を特定のリグに合わせると、別のリグで黙って違う骨を曲げるので、空にして使う側に入れさせる。
    [CreateAssetMenu(fileName = "FootPlacementSettings", menuName = "GameKit/Foot Placement Settings")]
    public sealed class FootPlacementSettings : ScriptableObject
    {
        [Header("足の接地")]
        [SerializeField, Min(0f), Tooltip("見た目の高さが体の高さを追う速さ (1/秒)。大きいほど段の跳びにすぐ追い付く")]
        private float _heightFollowSpeed = FootPlacementSpec.DefaultHeightFollowSpeed;

        [SerializeField, Min(0f), Tooltip("見た目と体の高さの差がこれを超えたら、追わずに即座に合わせる (m)。テレポートや落下")]
        private float _snapHeightDifference = FootPlacementSpec.DefaultSnapHeightDifference;

        [SerializeField, Min(0f), Tooltip("足元の地面を探す Raycast を、リグの床の高さからどれだけ上から撃つか (m)")]
        private float _raycastUp = FootPlacementSpec.DefaultRaycastUp;

        [SerializeField, Min(0f), Tooltip("足元の地面を探す Raycast が、リグの床の高さからどれだけ下まで届くか (m)")]
        private float _raycastDown = FootPlacementSpec.DefaultRaycastDown;

        [SerializeField, Min(0f), Tooltip("足の裏から足首の骨までの高さ (m)")]
        private float _footHeight = FootPlacementSpec.DefaultFootHeight;

        [SerializeField, Min(0f), Tooltip("低い方の足へ届かせるために腰を下げる上限 (m)")]
        private float _maxPelvisDrop = FootPlacementSpec.DefaultMaxPelvisDrop;

        [SerializeField, Range(0f, 89f), Tooltip("地面の傾きに合わせて足首を傾ける上限 (度)")]
        private float _maxFootTiltDegrees = FootPlacementSpec.DefaultMaxFootTiltDegrees;

        [SerializeField, Min(0f), Tooltip("IK の重みを目標へ寄せる速さ (1/秒)")]
        private float _weightBlendSpeed = FootPlacementSpec.DefaultWeightBlendSpeed;

        [SerializeField, Min(0f), Tooltip("カメラからこれより遠いキャラでは IK を切る (m)")]
        private float _ikCullDistance = FootPlacementSpec.DefaultIkCullDistance;

        [Header("階段の着地点")]
        [SerializeField, Min(0f), Tooltip("アニメーション上の足の裏の高さがこれを超えたら浮いた、これ以下で着いたとみなす (m)")]
        private float _liftHeight = StairStepSpec.DefaultLiftHeight;

        [SerializeField, Min(2), Tooltip("着地点の前後で地面の高さを測る点の数")]
        private int _probeCount = StairStepSpec.DefaultProbeCount;

        [SerializeField, Min(0f), Tooltip("地面の高さを測る点どうしの間隔 (m)")]
        private float _probeSpacing = StairStepSpec.DefaultProbeSpacing;

        [SerializeField, Min(0f), Tooltip("隣り合う点の高さの差がこれ以上なら段の縁とみなす (m)")]
        private float _edgeHeight = StairStepSpec.DefaultEdgeHeight;

        [SerializeField, Min(0f), Tooltip("着地点が縁からこれより近ければ踏面の中央へ寄せる (m)")]
        private float _edgeMargin = StairStepSpec.DefaultEdgeMargin;

        [SerializeField, Min(1f), Tooltip("歩幅を伸ばす比の上限。縮める比の下限はこの逆数")]
        private float _maxStrideScale = StairStepSpec.DefaultMaxStrideScale;

        [SerializeField, Min(0f), Tooltip("遊脚の弧の頂点が、上げた位置と着地点の高い方より上に空ける高さ (m)")]
        private float _arcClearance = StairStepSpec.DefaultArcClearance;

        [Header("段差での腰の高さ")]
        [SerializeField, Min(0.01f), Tooltip("腰の高さが段差を追う速さ (rad/秒)。大きいほど速く、段差がそのまま見える")]
        private float _stepFrequency = StepHeightSpec.DefaultFrequency;

        [SerializeField, Min(0f), Tooltip("追う腰の高さが、体の高さから離れてよい長さ (m)")]
        private float _stepMaxLag = StepHeightSpec.DefaultMaxLag;

        [Header("当たりと骨")]
        [SerializeField, Tooltip("足元の地面として当てるレイヤー")]
        private LayerMask _groundLayers = Physics.DefaultRaycastLayers;

        [SerializeField, Tooltip("左脚の付け根 (腿) の骨のパス")]
        private string _leftUpperLegPath = string.Empty;

        [SerializeField, Tooltip("左脚の中間 (脛) の骨のパス")]
        private string _leftLowerLegPath = string.Empty;

        [SerializeField, Tooltip("左脚の先 (足首) の骨のパス")]
        private string _leftFootPath = string.Empty;

        [SerializeField, Tooltip("右脚の付け根 (腿) の骨のパス")]
        private string _rightUpperLegPath = string.Empty;

        [SerializeField, Tooltip("右脚の中間 (脛) の骨のパス")]
        private string _rightLowerLegPath = string.Empty;

        [SerializeField, Tooltip("右脚の先 (足首) の骨のパス")]
        private string _rightFootPath = string.Empty;

        [SerializeField, Tooltip("腰の骨のパス。腰を下げるときに動かす")]
        private string _pelvisPath = string.Empty;

        public float HeightFollowSpeed
        {
            get => _heightFollowSpeed;
            set => _heightFollowSpeed = value;
        }

        public float SnapHeightDifference
        {
            get => _snapHeightDifference;
            set => _snapHeightDifference = value;
        }

        public float RaycastUp
        {
            get => _raycastUp;
            set => _raycastUp = value;
        }

        public float RaycastDown
        {
            get => _raycastDown;
            set => _raycastDown = value;
        }

        public float FootHeight
        {
            get => _footHeight;
            set => _footHeight = value;
        }

        public float MaxPelvisDrop
        {
            get => _maxPelvisDrop;
            set => _maxPelvisDrop = value;
        }

        public float MaxFootTiltDegrees
        {
            get => _maxFootTiltDegrees;
            set => _maxFootTiltDegrees = value;
        }

        public float WeightBlendSpeed
        {
            get => _weightBlendSpeed;
            set => _weightBlendSpeed = value;
        }

        public float IkCullDistance
        {
            get => _ikCullDistance;
            set => _ikCullDistance = value;
        }

        public float LiftHeight
        {
            get => _liftHeight;
            set => _liftHeight = value;
        }

        public int ProbeCount
        {
            get => _probeCount;
            set => _probeCount = value;
        }

        public float ProbeSpacing
        {
            get => _probeSpacing;
            set => _probeSpacing = value;
        }

        public float EdgeHeight
        {
            get => _edgeHeight;
            set => _edgeHeight = value;
        }

        public float EdgeMargin
        {
            get => _edgeMargin;
            set => _edgeMargin = value;
        }

        public float MaxStrideScale
        {
            get => _maxStrideScale;
            set => _maxStrideScale = value;
        }

        public float ArcClearance
        {
            get => _arcClearance;
            set => _arcClearance = value;
        }

        public float StepFrequency
        {
            get => _stepFrequency;
            set => _stepFrequency = value;
        }

        public float StepMaxLag
        {
            get => _stepMaxLag;
            set => _stepMaxLag = value;
        }

        public LayerMask GroundLayers
        {
            get => _groundLayers;
            set => _groundLayers = value;
        }

        public string LeftUpperLegPath
        {
            get => _leftUpperLegPath;
            set => _leftUpperLegPath = value;
        }

        public string LeftLowerLegPath
        {
            get => _leftLowerLegPath;
            set => _leftLowerLegPath = value;
        }

        public string LeftFootPath
        {
            get => _leftFootPath;
            set => _leftFootPath = value;
        }

        public string RightUpperLegPath
        {
            get => _rightUpperLegPath;
            set => _rightUpperLegPath = value;
        }

        public string RightLowerLegPath
        {
            get => _rightLowerLegPath;
            set => _rightLowerLegPath = value;
        }

        public string RightFootPath
        {
            get => _rightFootPath;
            set => _rightFootPath = value;
        }

        public string PelvisPath
        {
            get => _pelvisPath;
            set => _pelvisPath = value;
        }

        public FootPlacementSpec ToFootPlacementSpec()
        {
            try
            {
                return new FootPlacementSpec(
                    _heightFollowSpeed,
                    _snapHeightDifference,
                    _raycastUp,
                    _raycastDown,
                    _footHeight,
                    _maxPelvisDrop,
                    _maxFootTiltDegrees,
                    _weightBlendSpeed,
                    _ikCullDistance);
            }
            catch (ArgumentOutOfRangeException e)
            {
                throw new InvalidOperationException($"foot placement settings '{SourceName}' are invalid: {e.Message}", e);
            }
        }

        public StairStepSpec ToStairStepSpec()
        {
            try
            {
                return new StairStepSpec(
                    _liftHeight,
                    _probeCount,
                    _probeSpacing,
                    _edgeHeight,
                    _edgeMargin,
                    _maxStrideScale,
                    _arcClearance);
            }
            catch (ArgumentOutOfRangeException e)
            {
                throw new InvalidOperationException($"foot placement settings '{SourceName}' are invalid: {e.Message}", e);
            }
        }

        public StepHeightSpec ToStepHeightSpec()
        {
            try
            {
                return new StepHeightSpec(_stepFrequency, _stepMaxLag);
            }
            catch (ArgumentOutOfRangeException e)
            {
                throw new InvalidOperationException($"foot placement settings '{SourceName}' are invalid: {e.Message}", e);
            }
        }

        public void CopyFrom(FootPlacementSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            _heightFollowSpeed = spec.HeightFollowSpeed;
            _snapHeightDifference = spec.SnapHeightDifference;
            _raycastUp = spec.RaycastUp;
            _raycastDown = spec.RaycastDown;
            _footHeight = spec.FootHeight;
            _maxPelvisDrop = spec.MaxPelvisDrop;
            _maxFootTiltDegrees = spec.MaxFootTiltDegrees;
            _weightBlendSpeed = spec.WeightBlendSpeed;
            _ikCullDistance = spec.IkCullDistance;
        }

        public void CopyFrom(StairStepSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            _liftHeight = spec.LiftHeight;
            _probeCount = spec.ProbeCount;
            _probeSpacing = spec.ProbeSpacing;
            _edgeHeight = spec.EdgeHeight;
            _edgeMargin = spec.EdgeMargin;
            _maxStrideScale = spec.MaxStrideScale;
            _arcClearance = spec.ArcClearance;
        }

        private string SourceName => string.IsNullOrEmpty(name) ? "(unnamed foot placement settings)" : name;
    }
}

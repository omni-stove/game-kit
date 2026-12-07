using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // HumanFigure の歩幅・段差の追い方・止まっているとみなす速さ。差し替えたクリップの速さや段の高さに合わせてゲームが替える。
    [CreateAssetMenu(fileName = "HumanFigureSettings", menuName = "GameKit/Human Figure Settings")]
    public sealed class HumanFigureSettings : ScriptableObject
    {
        public const float DefaultStillSpeed = 0.05f;

        [Header("歩幅")]
        [SerializeField, Min(0.01f), Tooltip("歩きのクリップで体が進む速さ (m/秒)")]
        private float _walkClipSpeed = StrideSpec.DefaultWalkClipSpeed;

        [SerializeField, Min(0.01f), Tooltip("走りのクリップで体が進む速さ (m/秒)。歩きより速くする")]
        private float _runClipSpeed = StrideSpec.DefaultRunClipSpeed;

        [SerializeField, Min(0.01f), Tooltip("全力の走りのクリップで体が進む速さ (m/秒)。走りより速くする")]
        private float _fastRunClipSpeed = StrideSpec.DefaultFastRunClipSpeed;

        [SerializeField, Min(0.01f), Tooltip("この速さ (m/秒) で待機から歩きへ移りきる")]
        private float _walkStartSpeed = StrideSpec.DefaultWalkStartSpeed;

        [SerializeField, Min(0.01f), Tooltip("この速さ (m/秒) から全力の走りへ移り始める。走りのクリップの速さより速くする")]
        private float _fastRunStartSpeed = StrideSpec.DefaultFastRunStartSpeed;

        [SerializeField, Min(0.01f), Tooltip("足を運ぶ速さの倍率の下限。下回る速さでは足が滑る")]
        private float _minRate = StrideSpec.DefaultMinRate;

        [SerializeField, Min(0.01f), Tooltip("足を運ぶ速さの倍率の上限。上回る速さでは足が滑る")]
        private float _maxRate = StrideSpec.DefaultMaxRate;

        [SerializeField, Range(0f, 180f), Tooltip("体の前からこの角度 (度) を超えて動くと後ろ歩きにする")]
        private float _backwardDegrees = StrideSpec.DefaultBackwardDegrees;

        [SerializeField, Range(0f, 180f), Tooltip("後ろ歩きの間、この角度 (度) の内へ戻ると前歩きに戻す。後ろ歩きにする角度以下にする")]
        private float _forwardDegrees = StrideSpec.DefaultForwardDegrees;

        [SerializeField, Min(0f), Tooltip("これより遅い動き (m/秒) は止まっているとみなし、足を運ばない")]
        private float _stillSpeed = DefaultStillSpeed;

        [Header("段差")]
        [SerializeField, Min(0.01f), Tooltip("腰の高さが段の高さを追う速さ (1/秒)。大きいほど段の跳びにすぐ追い付く")]
        private float _stepFrequency = StepHeightSpec.DefaultFrequency;

        [SerializeField, Min(0f), Tooltip("追う腰の高さが、体の高さから離れてよい長さ (m)")]
        private float _stepMaxLag = StepHeightSpec.DefaultMaxLag;

        [SerializeField, Min(0.01f), Tooltip("体の高さがこれより跳んだら (m) 段差として追わずに合わせる。テレポートや落下")]
        private float _stepSnapDistance = StepHeightSpec.DefaultSnapDistance;

        [SerializeField, Min(0.001f), Tooltip("長いフレームで行き過ぎないよう、1 歩で進める時間の上限 (秒)")]
        private float _stepMaxSeconds = StepHeightSpec.DefaultMaxStepSeconds;

        public float WalkClipSpeed
        {
            get => _walkClipSpeed;
            set => _walkClipSpeed = value;
        }

        public float RunClipSpeed
        {
            get => _runClipSpeed;
            set => _runClipSpeed = value;
        }

        public float FastRunClipSpeed
        {
            get => _fastRunClipSpeed;
            set => _fastRunClipSpeed = value;
        }

        public float WalkStartSpeed
        {
            get => _walkStartSpeed;
            set => _walkStartSpeed = value;
        }

        public float FastRunStartSpeed
        {
            get => _fastRunStartSpeed;
            set => _fastRunStartSpeed = value;
        }

        public float MinRate
        {
            get => _minRate;
            set => _minRate = value;
        }

        public float MaxRate
        {
            get => _maxRate;
            set => _maxRate = value;
        }

        public float BackwardDegrees
        {
            get => _backwardDegrees;
            set => _backwardDegrees = value;
        }

        public float ForwardDegrees
        {
            get => _forwardDegrees;
            set => _forwardDegrees = value;
        }

        public float StillSpeed
        {
            get => _stillSpeed;
            set => _stillSpeed = value;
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

        public float StepSnapDistance
        {
            get => _stepSnapDistance;
            set => _stepSnapDistance = value;
        }

        public float StepMaxSeconds
        {
            get => _stepMaxSeconds;
            set => _stepMaxSeconds = value;
        }

        private string SourceName => string.IsNullOrEmpty(name) ? "(unnamed human figure settings)" : name;

        public StrideSpec ToStrideSpec()
        {
            try
            {
                return new StrideSpec(
                    _walkClipSpeed, _runClipSpeed, _fastRunClipSpeed, _walkStartSpeed, _fastRunStartSpeed, _minRate, _maxRate, _backwardDegrees, _forwardDegrees);
            }
            catch (ArgumentOutOfRangeException e)
            {
                throw new InvalidOperationException($"human figure settings '{SourceName}' are invalid: {e.Message}", e);
            }
        }

        public StepHeightSpec ToStepHeightSpec()
        {
            try
            {
                return new StepHeightSpec(_stepFrequency, _stepMaxLag, _stepSnapDistance, _stepMaxSeconds);
            }
            catch (ArgumentOutOfRangeException e)
            {
                throw new InvalidOperationException($"human figure settings '{SourceName}' are invalid: {e.Message}", e);
            }
        }

        public float ToStillSpeed()
        {
            try
            {
                return SpecGuard.NonNegativeFinite(_stillSpeed, nameof(StillSpeed));
            }
            catch (ArgumentOutOfRangeException e)
            {
                throw new InvalidOperationException($"human figure settings '{SourceName}' are invalid: {e.Message}", e);
            }
        }
    }
}

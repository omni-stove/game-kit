using System;
using GameKit.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    [CreateAssetMenu(fileName = "CharacterStrideSettings", menuName = "Shooter/Character Stride Settings")]
    public sealed class CharacterStrideSettings : ScriptableObject
    {
        public const string ResourcePath = PresentationCatalog.ResourceFolder + "/CharacterStrideSettings";

        public const float DefaultSharpness = 12f;
        public const float DefaultHipShare = 0.6f;

        // 階段を下る間は接地が切れ切れになるので、宙に浮いてもしばらく足を運び続ける。
        public const float DefaultAirborneSeconds = 0.25f;

        // これより速い動きは瞬間移動とみなす。
        public const float DefaultMaxSpeed = 15f;

        [SerializeField, Tooltip("人型のリグに、実際に動く速さと向きで足を運ぶ部品 (CharacterStride) を自動で付けるか。リグのコントローラに StrideRate の値が無ければ、付けても何もしない")]
        private bool _attachToCharacters;

        [Header("クリップが進む速さ (m/s)")]
        [SerializeField, Min(0.01f), Tooltip("歩きのクリップが 1 倍速で進む速さ。差し替えたクリップのルートの移動量に合わせる")]
        private float _walkClipSpeed = StrideSpec.DefaultWalkClipSpeed;

        [SerializeField, Min(0.01f), Tooltip("走りのクリップが 1 倍速で進む速さ。歩きより速くする")]
        private float _runClipSpeed = StrideSpec.DefaultRunClipSpeed;

        [SerializeField, Min(0.01f), Tooltip("速い走り (FastRun) のクリップが 1 倍速で進む速さ。走りより速くする")]
        private float _fastRunClipSpeed = StrideSpec.DefaultFastRunClipSpeed;

        [Header("混ぜ方")]
        [SerializeField, Min(0.01f), Tooltip("待機から歩きへ移りきる速さ (m/s)")]
        private float _walkStartSpeed = StrideSpec.DefaultWalkStartSpeed;

        [SerializeField, Min(0.01f), Tooltip("速い走りへ移りきる速さ (m/s)。走りのクリップの速さより速くする")]
        private float _fastRunStartSpeed = StrideSpec.DefaultFastRunStartSpeed;

        [SerializeField, Min(0.01f), Tooltip("再生速度の下限。これより遅く動くと足が滑る")]
        private float _minRate = StrideSpec.DefaultMinRate;

        [SerializeField, Min(0.01f), Tooltip("再生速度の上限。これより速く動くと足が滑る")]
        private float _maxRate = StrideSpec.DefaultMaxRate;

        [Header("向き")]
        [SerializeField, Range(0f, 180f), Tooltip("進む向きが体の正面からこの角度 (度) を超えたら後ろ歩きにする")]
        private float _backwardDegrees = StrideSpec.DefaultBackwardDegrees;

        [SerializeField, Range(0f, 180f), Tooltip("後ろ歩きの間、この角度 (度) を下回るまで前歩きに戻さない。後ろ歩きにする角度以下にする")]
        private float _forwardDegrees = StrideSpec.DefaultForwardDegrees;

        [SerializeField, Range(0f, 1f), Tooltip("足を進む向きへ向ける角度のうち、腰を回す割合。残りは腿を回す")]
        private float _hipShare = DefaultHipShare;

        [Header("追い方")]
        [SerializeField, Min(0.01f), Tooltip("速さと足の向きを実際へ寄せる速さ (1/秒)。大きいほど速い")]
        private float _sharpness = DefaultSharpness;

        [SerializeField, Min(0f), Tooltip("宙に浮いても、この秒数までは足の運びを続ける")]
        private float _airborneSeconds = DefaultAirborneSeconds;

        [SerializeField, Min(0.01f), Tooltip("これ (m/s) より速い動きは瞬間移動とみなし、足の運びに使わない")]
        private float _maxSpeed = DefaultMaxSpeed;

        [SerializeField, Tooltip("構えている間も歩く状態で足を運ぶか。キットの構えの状態は動かない姿勢 1 枚なので、オフにすると構えたまま動くと足が滑る。カバーからの覗き込みはオンでも構えの状態にする")]
        private bool _walksWhileAiming = true;

        public bool AttachToCharacters
        {
            get => _attachToCharacters;
            set => _attachToCharacters = value;
        }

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

        public float HipShare
        {
            get => _hipShare;
            set => _hipShare = value;
        }

        public float Sharpness
        {
            get => _sharpness;
            set => _sharpness = value;
        }

        public float AirborneSeconds
        {
            get => _airborneSeconds;
            set => _airborneSeconds = value;
        }

        public float MaxSpeed
        {
            get => _maxSpeed;
            set => _maxSpeed = value;
        }

        public bool WalksWhileAiming
        {
            get => _walksWhileAiming;
            set => _walksWhileAiming = value;
        }

        public static CharacterStrideSettings Load()
        {
            var fromContent = GameContent.Pick(c => c.CharacterStride);
            return fromContent != null ? fromContent : Resources.Load<CharacterStrideSettings>(ResourcePath);
        }

        public StrideSpec ToStrideSpec()
        {
            try
            {
                return new StrideSpec(
                    _walkClipSpeed,
                    _runClipSpeed,
                    _fastRunClipSpeed,
                    _walkStartSpeed,
                    _fastRunStartSpeed,
                    _minRate,
                    _maxRate,
                    _backwardDegrees,
                    _forwardDegrees);
            }
            catch (ArgumentOutOfRangeException e)
            {
                var source = string.IsNullOrEmpty(name) ? "(unnamed character stride settings)" : name;
                throw new InvalidOperationException($"character stride settings '{source}' are invalid: {e.Message}", e);
            }
        }
    }
}

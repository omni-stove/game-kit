using System;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    [CreateAssetMenu(fileName = "CharacterRunHoldSettings", menuName = "Shooter/Character Run Hold Settings")]
    public sealed class CharacterRunHoldSettings : ScriptableObject
    {
        public const string ResourcePath = PresentationCatalog.ResourceFolder + "/CharacterRunHoldSettings";

        public const float DefaultRaiseSharpness = 9f;

        // 撃ち始めに銃口が横を向いて見えないよう、抱えるときより速く戻す。
        public const float DefaultReturnSharpness = 22f;
        public const float DefaultSwingSharpness = 18f;
        public const float DefaultMoveSwingMeters = 0.035f;
        public const float DefaultHoldSwingMeters = 0.06f;
        public const float DefaultMoveSwingYawDegrees = 7f;
        public const float DefaultHoldSwingYawDegrees = 12f;
        public const float DefaultSwingRollDegrees = 6f;
        public const float DefaultPitchShare = 0.3f;

        public static readonly Vector3 DefaultHoldPosition = new Vector3(0.17f, 1.05f, 0.24f);
        public static readonly Vector3 DefaultHoldEuler = new Vector3(-28f, -48f, 0f);

        [SerializeField, Tooltip("三人称のプレイヤーの体に、移動中に武器を足の運びに合わせて振り、ダッシュ中の銃を体の前に抱える部品 (CharacterRunHold) を付けるか")]
        private bool _attachToPlayers;

        [SerializeField, Min(0.01f), Tooltip("左右の足がこれだけ (m) 前後に離れたら振りきる")]
        private float _fullStrideMeters = WeaponRunHoldSpec.DefaultFullStrideMeters;

        [SerializeField, Min(0.01f), Tooltip("振りきる水平の速さ (m/s)。これより遅いと、速さに比べて小さく振る")]
        private float _fullSwingSpeed = WeaponRunHoldSpec.DefaultFullSwingSpeed;

        [SerializeField, Min(0.01f), Tooltip("抱えるときに寄せる速さ (1/秒)")]
        private float _raiseSharpness = DefaultRaiseSharpness;

        [SerializeField, Min(0.01f), Tooltip("構えに戻す速さ (1/秒)")]
        private float _returnSharpness = DefaultReturnSharpness;

        [SerializeField, Min(0.01f), Tooltip("歩調の振りを寄せる速さ (1/秒)")]
        private float _swingSharpness = DefaultSwingSharpness;

        [SerializeField, Min(0f), Tooltip("抱えていないときに左右へ振る片側の幅 (m)")]
        private float _moveSwingMeters = DefaultMoveSwingMeters;

        [SerializeField, Min(0f), Tooltip("抱えているときに左右へ振る片側の幅 (m)")]
        private float _holdSwingMeters = DefaultHoldSwingMeters;

        [SerializeField, Range(0f, 90f), Tooltip("抱えていないときに左右へ振る片側の向き (度)")]
        private float _moveSwingYawDegrees = DefaultMoveSwingYawDegrees;

        [SerializeField, Range(0f, 90f), Tooltip("抱えているときに左右へ振る片側の向き (度)")]
        private float _holdSwingYawDegrees = DefaultHoldSwingYawDegrees;

        [SerializeField, Range(0f, 90f), Tooltip("振りに合わせて銃を傾ける片側の角度 (度)")]
        private float _swingRollDegrees = DefaultSwingRollDegrees;

        [SerializeField, Range(0f, 1f), Tooltip("目線の上下のうち、抱えた銃の向きに残す割合")]
        private float _pitchShare = DefaultPitchShare;

        [SerializeField, Tooltip("体のルートから見た、抱えた銃の握りの位置 (m)")]
        private Vector3 _holdPosition = DefaultHoldPosition;

        [SerializeField, Tooltip("抱えた銃の向き (度)")]
        private Vector3 _holdEuler = DefaultHoldEuler;

        public bool AttachToPlayers
        {
            get => _attachToPlayers;
            set => _attachToPlayers = value;
        }

        public float FullStrideMeters
        {
            get => _fullStrideMeters;
            set => _fullStrideMeters = value;
        }

        public float FullSwingSpeed
        {
            get => _fullSwingSpeed;
            set => _fullSwingSpeed = value;
        }

        public float RaiseSharpness
        {
            get => _raiseSharpness;
            set => _raiseSharpness = value;
        }

        public float ReturnSharpness
        {
            get => _returnSharpness;
            set => _returnSharpness = value;
        }

        public float SwingSharpness
        {
            get => _swingSharpness;
            set => _swingSharpness = value;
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

        public float PitchShare
        {
            get => _pitchShare;
            set => _pitchShare = value;
        }

        public Vector3 HoldPosition
        {
            get => _holdPosition;
            set => _holdPosition = value;
        }

        public Vector3 HoldEuler
        {
            get => _holdEuler;
            set => _holdEuler = value;
        }

        public static CharacterRunHoldSettings Load()
        {
            var fromContent = GameContent.Pick(c => c.CharacterRunHold);
            return fromContent != null ? fromContent : Resources.Load<CharacterRunHoldSettings>(ResourcePath);
        }

        public WeaponRunHoldSpec ToRunHoldSpec()
        {
            try
            {
                return new WeaponRunHoldSpec(_fullStrideMeters, _fullSwingSpeed);
            }
            catch (ArgumentOutOfRangeException e)
            {
                var source = string.IsNullOrEmpty(name) ? "(unnamed character run hold settings)" : name;
                throw new InvalidOperationException($"character run hold settings '{source}' are invalid: {e.Message}", e);
            }
        }
    }
}

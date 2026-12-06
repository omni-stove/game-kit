using System;
using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterAnimator))]
    // CharacterAnimator (120) が足を床に合わせたあと、CharacterWeaponHold (130) が腕を曲げる前に動かす。
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class CharacterStepSmoothing : MonoBehaviour, ICharacterVisualLift
    {
        public const int ExecutionOrder = 125;

        public const string LogTag = "[CharacterStepSmoothing]";

        private CharacterAnimator _character;
        private CharacterController _controller;
        private Animator _boundAnimator;
        private FootPlacementRig _feet;
        private FootPlacementSettings _specSource;
        private HumanLegs _legs;
        private StepHeightTracker _tracker;

        public float Lift { get; private set; }

        public static bool AttachIfEnabled(CharacterAnimator character)
        {
            if (character == null || character.GetComponent<CharacterStepSmoothing>() != null)
            {
                return false;
            }

            var settings = character.FootSettings != null ? character.FootSettings : CharacterFootPlacementSettings.Load();
            if (settings == null || !settings.SmoothStepHeight)
            {
                return false;
            }

            character.gameObject.AddComponent<CharacterStepSmoothing>();
            return true;
        }

        private void Awake()
        {
            // 専用サーバーには画面が無く、見せる相手がいない。
            if (NetStartup.ShouldDisablePresentation(NetStartup.IsDedicatedServerBuild))
            {
                enabled = false;
            }
        }

        private void OnDisable()
        {
            Lift = 0f;
            _tracker?.Reset();
        }

        private void LateUpdate()
        {
            Refresh(Time.deltaTime);
        }

        public void Refresh(float deltaSeconds)
        {
            Lift = 0f;
            if (_character == null)
            {
                _character = GetComponent<CharacterAnimator>();
                _controller = GetComponent<CharacterController>();
            }

            var animator = _character.Animator;
            if (!_character.IsBuilt || !Bind(animator))
            {
                return;
            }

            Lift = _character.VisualHeightOffset;

            // 足を合わせていないフレームは骨が書き直されないことがあり、動かすと積み重なる。
            if (_feet == null || !(_feet.Weight > 0f) || !(deltaSeconds > 0f))
            {
                _tracker?.Reset();
                return;
            }

            var tracker = Tracker();
            var target = animator.transform.position.y - _feet.PelvisDrop;
            var height = tracker.Track(target, deltaSeconds);
            _legs.MoveHips(Vector3.up * (height - target), transform.forward);
            var skin = _controller != null ? _controller.skinWidth : 0f;
            Lift += height - target - _feet.PelvisDrop + skin;
        }

        private bool Bind(Animator animator)
        {
            if (animator != null && animator == _boundAnimator)
            {
                return _legs != null;
            }

            _boundAnimator = animator;
            _legs = HumanLegs.Bind(animator);
            _feet = _character.FootRig;
            _tracker?.Reset();
            return _legs != null;
        }

        private StepHeightTracker Tracker()
        {
            var source = _feet.Settings;
            if (_tracker != null && source == _specSource)
            {
                return _tracker;
            }

            _specSource = source;
            _tracker = new StepHeightTracker(StepSpec(source));
            return _tracker;
        }

        private StepHeightSpec StepSpec(FootPlacementSettings source)
        {
            if (source == null)
            {
                return StepHeightSpec.Default;
            }

            try
            {
                return source.ToStepHeightSpec();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogWarning($"{LogTag} '{name}' の段差の設定が使えないので、既定値で追います: {e.Message}", this);
                return StepHeightSpec.Default;
            }
        }
    }
}

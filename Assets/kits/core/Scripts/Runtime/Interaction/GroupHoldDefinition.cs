using System;
using UnityEngine;

namespace GameKit.Runtime
{
    [CreateAssetMenu(fileName = "GroupHold", menuName = "Game Kit/Group Hold")]
    public sealed class GroupHoldDefinition : ScriptableObject
    {
        public const string DefaultInteractActionPath = "Player/Interact";

        [SerializeField, Min(1), Tooltip("同時に押している必要のある人数")]
        private int _requiredCount = GroupHoldSpec.DefaultRequiredCount;

        [SerializeField, Min(0f), Tooltip("揃って押し続ける秒数")]
        private float _holdSeconds = GroupHoldSpec.DefaultHoldSeconds;

        [SerializeField, Tooltip("人数が欠けたときに経過を 0 に戻すか。外すと経過を残して止める")]
        private bool _resetOnInterrupt = GroupHoldSpec.DefaultResetOnInterrupt;

        [SerializeField, Tooltip("この端末で押す入力の、プロジェクト全体の Input Actions 内のパス (Map/Action)。空なら入力では押さない")]
        private string _interactActionPath = DefaultInteractActionPath;

        public int RequiredCount
        {
            get => _requiredCount;
            set => _requiredCount = value;
        }

        public float HoldSeconds
        {
            get => _holdSeconds;
            set => _holdSeconds = value;
        }

        public bool ResetOnInterrupt
        {
            get => _resetOnInterrupt;
            set => _resetOnInterrupt = value;
        }

        public string InteractActionPath
        {
            get => _interactActionPath;
            set => _interactActionPath = value;
        }

        public GroupHoldSpec ToSpec()
        {
            try
            {
                return new GroupHoldSpec(_requiredCount, _holdSeconds, _resetOnInterrupt);
            }
            catch (ArgumentOutOfRangeException e)
            {
                throw new InvalidOperationException($"group hold definition '{SourceName}' is invalid: {e.Message}", e);
            }
        }

        public void CopyFrom(GroupHoldSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            _requiredCount = spec.RequiredCount;
            _holdSeconds = spec.HoldSeconds;
            _resetOnInterrupt = spec.ResetOnInterrupt;
        }

        private string SourceName => string.IsNullOrEmpty(name) ? "(unnamed group hold definition)" : name;
    }
}

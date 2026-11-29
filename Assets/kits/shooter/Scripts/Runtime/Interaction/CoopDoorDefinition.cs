using System;
using UnityEngine;

namespace Shooter.Runtime
{
    // 人数と秒数は core の GroupHoldDefinition が持つので、ここには扉の開き方だけを置く。
    [CreateAssetMenu(fileName = "CoopDoor", menuName = "Shooter/Coop Door")]
    public sealed class CoopDoorDefinition : ScriptableObject
    {
        [SerializeField, Tooltip("済んだら扉の板を動かす量 (板の親の座標)")]
        private Vector3 _openOffset = CoopDoor.DefaultOpenOffset;

        [SerializeField, Min(0f), Tooltip("扉が開き切るまでの秒数。0 ならすぐ開く")]
        private float _openSeconds = CoopDoor.DefaultOpenSeconds;

        public Vector3 OpenOffset
        {
            get => _openOffset;
            set => _openOffset = value;
        }

        public float OpenSeconds
        {
            get => _openSeconds;
            set => _openSeconds = value;
        }

        public void Validate()
        {
            if (!(_openSeconds >= 0f) || float.IsInfinity(_openSeconds))
            {
                throw new InvalidOperationException(
                    $"coop door definition '{SourceName}' open seconds {_openSeconds} must not be negative and must be finite");
            }

            if (!IsFinite(_openOffset.x) || !IsFinite(_openOffset.y) || !IsFinite(_openOffset.z))
            {
                throw new InvalidOperationException($"coop door definition '{SourceName}' open offset {_openOffset} must be finite");
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private string SourceName => string.IsNullOrEmpty(name) ? "(unnamed coop door definition)" : name;
    }
}

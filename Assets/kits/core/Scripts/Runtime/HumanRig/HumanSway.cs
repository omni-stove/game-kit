using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 骨の姿勢から、ならした姿勢を引いた速い揺れを取り出す。構えやしゃがみで姿勢そのものが変わった分は、時間とともに揺れから消える。
    public sealed class HumanSway
    {
        private Vector3 _meanPosition;
        private Quaternion _meanRotation = Quaternion.identity;
        private Vector3 _offset;
        private Quaternion _turn = Quaternion.identity;
        private bool _started;

        public void Reset()
        {
            _started = false;
            _offset = Vector3.zero;
            _turn = Quaternion.identity;
        }

        // position と rotation は、体の移動と向きを除いたもの。
        public void Step(Vector3 position, Quaternion rotation, float sharpness, float deltaSeconds)
        {
            SpecGuard.PositiveFinite(sharpness, nameof(sharpness));
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            if (!_started)
            {
                _started = true;
                _meanPosition = position;
                _meanRotation = rotation;
            }

            var blend = 1f - Mathf.Exp(-sharpness * deltaSeconds);
            _meanPosition = Vector3.Lerp(_meanPosition, position, blend);
            _meanRotation = Quaternion.Slerp(_meanRotation, rotation, blend);
            _offset = position - _meanPosition;
            _turn = rotation * Quaternion.Inverse(_meanRotation);
        }

        public Vector3 Offset(float share, float maxMeters)
        {
            return Vector3.ClampMagnitude(_offset * share, maxMeters);
        }

        public Quaternion Turn(float share, float maxDegrees)
        {
            return Quaternion.RotateTowards(Quaternion.identity, Quaternion.Slerp(Quaternion.identity, _turn, share), maxDegrees);
        }
    }
}

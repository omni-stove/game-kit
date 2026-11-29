using System;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    [Serializable]
    public sealed class EnemyNavigationSettings
    {
        [SerializeField, Min(0f), Tooltip("行き先がこの距離 (m) 以上動いたときだけ経路を引き直す")]
        private float _repathDistance = EnemyNavigationSpec.DefaultRepathDistance;

        [SerializeField, Min(0.01f), Tooltip("進めないままこの秒数が経ったら詰まったとみなして立て直す")]
        private float _stuckSeconds = EnemyNavigationSpec.DefaultStuckSeconds;

        [SerializeField, Min(0.01f), Tooltip("この距離 (m) 動けば進めたとみなす")]
        private float _stuckProgressDistance = EnemyNavigationSpec.DefaultStuckProgressDistance;

        [SerializeField, Min(0.01f), Tooltip("行き先がこの距離 (m) 以上変わったら、詰まりの数え直しを始める")]
        private float _stuckGoalChangeDistance = EnemyNavigationSpec.DefaultStuckGoalChangeDistance;

        [SerializeField, Min(0.01f), Tooltip("詰まったときに寄り道する地点を探す半径 (m)")]
        private float _sidestepRadius = EnemyNavigationSpec.DefaultSidestepRadius;

        [SerializeField, Min(0f), Tooltip("寄り道する地点として選ぶ、今の位置からの最短の距離 (m)。探す半径以下")]
        private float _sidestepMinDistance = EnemyNavigationSpec.DefaultSidestepMinDistance;

        [SerializeField, Min(1), Tooltip("寄り道する地点を探す回数")]
        private int _sidestepAttempts = EnemyNavigationSpec.DefaultSidestepAttempts;

        [SerializeField, Min(0.01f), Tooltip("寄り道を続ける秒数の上限")]
        private float _sidestepSeconds = EnemyNavigationSpec.DefaultSidestepSeconds;

        [SerializeField, Min(0f), Tooltip("詰まりが解けずに移すとき、経路の上でこの距離 (m) より先の角へ移す")]
        private float _warpLookAhead = EnemyNavigationSpec.DefaultWarpLookAhead;

        [SerializeField, Min(0.01f), Tooltip("NavMesh から外れたとき、戻れるかを試し直す間隔 (秒)")]
        private float _offMeshRetryInterval = EnemyNavigationSpec.DefaultOffMeshRetryInterval;

        public float RepathDistance
        {
            get => _repathDistance;
            set => _repathDistance = value;
        }

        public float StuckSeconds
        {
            get => _stuckSeconds;
            set => _stuckSeconds = value;
        }

        public float StuckProgressDistance
        {
            get => _stuckProgressDistance;
            set => _stuckProgressDistance = value;
        }

        public float StuckGoalChangeDistance
        {
            get => _stuckGoalChangeDistance;
            set => _stuckGoalChangeDistance = value;
        }

        public float SidestepRadius
        {
            get => _sidestepRadius;
            set => _sidestepRadius = value;
        }

        public float SidestepMinDistance
        {
            get => _sidestepMinDistance;
            set => _sidestepMinDistance = value;
        }

        public int SidestepAttempts
        {
            get => _sidestepAttempts;
            set => _sidestepAttempts = value;
        }

        public float SidestepSeconds
        {
            get => _sidestepSeconds;
            set => _sidestepSeconds = value;
        }

        public float WarpLookAhead
        {
            get => _warpLookAhead;
            set => _warpLookAhead = value;
        }

        public float OffMeshRetryInterval
        {
            get => _offMeshRetryInterval;
            set => _offMeshRetryInterval = value;
        }

        public EnemyNavigationSpec ToSpec()
        {
            return new EnemyNavigationSpec(
                _repathDistance,
                _stuckSeconds,
                _stuckProgressDistance,
                _stuckGoalChangeDistance,
                _sidestepRadius,
                _sidestepMinDistance,
                _sidestepAttempts,
                _sidestepSeconds,
                _warpLookAhead,
                _offMeshRetryInterval);
        }

        public void CopyFrom(EnemyNavigationSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            _repathDistance = spec.RepathDistance;
            _stuckSeconds = spec.StuckSeconds;
            _stuckProgressDistance = spec.StuckProgressDistance;
            _stuckGoalChangeDistance = spec.StuckGoalChangeDistance;
            _sidestepRadius = spec.SidestepRadius;
            _sidestepMinDistance = spec.SidestepMinDistance;
            _sidestepAttempts = spec.SidestepAttempts;
            _sidestepSeconds = spec.SidestepSeconds;
            _warpLookAhead = spec.WarpLookAhead;
            _offMeshRetryInterval = spec.OffMeshRetryInterval;
        }
    }
}

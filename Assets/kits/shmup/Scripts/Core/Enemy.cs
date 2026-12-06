using System;
using System.Collections.Generic;
using System.Numerics;

namespace Shmup.Core
{
    public sealed class Enemy
    {
        private const float _tolerance = 1e-4f;

        private readonly PatternCatalog _patterns;
        private readonly IReadOnlyList<Vector2> _path;
        private int _nextPoint;
        private PatternPlayer _pattern;
        private float _rest;
        private bool _resting;

        internal Enemy(int index, EnemySpec spec, SpawnSpec spawn, bool isBoss, PatternCatalog patterns)
        {
            Index = index;
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _patterns = patterns ?? throw new ArgumentNullException(nameof(patterns));
            _path = (spawn ?? throw new ArgumentNullException(nameof(spawn))).Path;
            IsBoss = isBoss;
            Position = _path[0];
            _nextPoint = 1;
            EnterPhase(0);
        }

        // 現れた順の番号。倒れて一覧から抜けても変わらないので、表示が敵を見分けるのに使う。
        public int Index { get; }

        public EnemySpec Spec { get; }

        public bool IsBoss { get; }

        public Vector2 Position { get; private set; }

        public int Phase { get; private set; }

        public PhaseSpec CurrentPhase => Spec.Phases[Phase];

        public int Health { get; private set; }

        public float PhaseSeconds { get; private set; }

        public bool IsLastPhase => Phase == Spec.Phases.Count - 1;

        public bool AtPathEnd => _nextPoint >= _path.Count;

        public bool PhaseTimedOut => CurrentPhase.HasTimeLimit && PhaseSeconds >= CurrentPhase.Seconds - _tolerance;

        internal void EnterPhase(int phase)
        {
            Phase = phase;
            Health = CurrentPhase.Health;
            PhaseSeconds = 0f;
            _pattern = CurrentPhase.PatternId.Length == 0 ? null : new PatternPlayer(_patterns, CurrentPhase.PatternId);
            _resting = false;
            _rest = 0f;
        }

        internal void Move(float stepSeconds)
        {
            var distance = Spec.Speed * stepSeconds;
            while (distance > 0f && _nextPoint < _path.Count)
            {
                var to = _path[_nextPoint];
                var gap = Vector2.Distance(Position, to);
                if (gap <= distance)
                {
                    Position = to;
                    distance -= gap;
                    _nextPoint++;
                    continue;
                }

                Position += (to - Position) * (distance / gap);
                distance = 0f;
            }
        }

        internal void Tick(float stepSeconds)
        {
            PhaseSeconds += stepSeconds;
        }

        // 弾幕を撃ち終えたら Rest 秒おいて頭から撃ち直す。休みの最後の刻みで撃ち直すので、休みが 0 なら撃ち終えた次の刻みで撃つ。
        internal int Fire(Vector2 target, BulletPool pool, float stepSeconds)
        {
            if (_pattern == null)
            {
                return 0;
            }

            if (_resting)
            {
                _rest -= stepSeconds;
                if (_rest > _tolerance)
                {
                    return 0;
                }

                _resting = false;
                _pattern.Restart();
            }

            var fired = _pattern.Step(Position, target, pool);
            if (_pattern.Finished)
            {
                _resting = true;
                _rest = CurrentPhase.Rest;
            }

            return fired;
        }

        internal void Damage(int amount)
        {
            Health = Math.Max(0, Health - amount);
        }
    }
}

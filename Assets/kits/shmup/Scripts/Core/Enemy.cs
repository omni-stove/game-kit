using System;
using System.Numerics;
using GameKit.Core;
using GameKit.Navigation;

namespace Shmup.Core
{
    public sealed class Enemy
    {
        private const float _tolerance = 1e-4f;

        private readonly PatternCatalog _patterns;
        private readonly PathFollower _path;
        private PatternPlayer _pattern;
        private float _rest;
        private bool _resting;

        internal Enemy(int index, EnemySpec spec, SpawnSpec spawn, bool isBoss, PatternCatalog patterns)
        {
            Index = index;
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _patterns = patterns ?? throw new ArgumentNullException(nameof(patterns));
            var points = (spawn ?? throw new ArgumentNullException(nameof(spawn))).Path;
            _path = new PathFollower(points, 1);
            IsBoss = isBoss;
            Position = points[0];
            EnterPhase(0);
        }

        // 現れた順の番号。倒れて一覧から抜けても変わらないので、表示が敵を見分けるのに使う。
        public int Index { get; }

        public EnemySpec Spec { get; }

        public bool IsBoss { get; }

        public Vector2 Position { get; private set; }

        public Vector2 Moved { get; private set; }

        public int Phase { get; private set; }

        public PhaseSpec CurrentPhase => Spec.Phases[Phase];

        // 段ごとに満タンから削るので、段が替わるたびに作り直す。
        public Health Health { get; private set; }

        public float PhaseSeconds { get; private set; }

        // 最後に自機の弾が当たってからの秒。まだ当たっていなければ無限大にし、0 秒と取り違えないようにする。
        // 段が替わっても戻さないのは、段を削り切った当たりも被弾として見せるため。
        public float SinceHit { get; private set; } = float.PositiveInfinity;

        public bool IsLastPhase => Phase == Spec.Phases.Count - 1;

        public bool AtPathEnd => _path.Finished;

        public bool PhaseTimedOut => CurrentPhase.HasTimeLimit && PhaseSeconds >= CurrentPhase.Seconds - _tolerance;

        internal void EnterPhase(int phase)
        {
            Phase = phase;
            Health = new Health(CurrentPhase.Health);
            PhaseSeconds = 0f;
            _pattern = CurrentPhase.PatternId.Length == 0 ? null : new PatternPlayer(_patterns, CurrentPhase.PatternId);
            _resting = false;
            _rest = 0f;
        }

        internal void Move(float stepSeconds)
        {
            var position = Position;
            _path.Advance(ref position, Spec.Speed * stepSeconds);
            Moved = position - Position;
            Position = position;
        }

        internal void Tick(float stepSeconds)
        {
            PhaseSeconds += stepSeconds;
            SinceHit += stepSeconds;
        }

        internal void Struck()
        {
            SinceHit = 0f;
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
    }
}

using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 刻みのダメージを当てる手を差し替えられるのは、無敵の間は受けない・当たった知らせを出すなど、ダメージの通り道をゲームが持つため。
    // 渡さなければ Health へそのまま当てる。
    public sealed class StatusEffectHealth
    {
        private readonly StatusEffects _effects = new StatusEffects();
        private readonly List<StatusEffectTick> _ticks = new List<StatusEffectTick>();
        private readonly List<string> _ended = new List<string>();
        private readonly List<string> _cleared = new List<string>();
        private readonly Action<StatusEffectTick> _applyTick;
        private bool _advancing;

        public StatusEffectHealth(Health health, Action<StatusEffectTick> applyTick = null)
        {
            Health = health ?? throw new ArgumentNullException(nameof(health));
            _applyTick = applyTick ?? new Action<StatusEffectTick>(ApplyToHealth);
        }

        public event Action<string> Started;

        public event Action<string> Ended;

        public Health Health { get; }

        public IReadOnlyList<ActiveStatusEffect> Active => _effects.Active;

        public int Count => _effects.Count;

        public bool Has(string kindId) => _effects.Has(kindId);

        public float RemainingSeconds(string kindId) => _effects.RemainingSeconds(kindId);

        // 倒れた体にかけても何も起こさず null を返す。倒れた後に毒の知らせだけが残らないようにするため。
        public ActiveStatusEffect Afflict(StatusEffectSpec spec, int? sourceId, string sourceItemId)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (Health.IsDead)
            {
                return null;
            }

            var isNew = !_effects.Has(spec.KindId);
            var effect = _effects.Afflict(spec, sourceId, sourceItemId);
            if (isNew)
            {
                Started?.Invoke(effect.KindId);
            }

            return effect;
        }

        public void Advance(float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));

            // 刻みの一覧を使い回しているので、当てる手や知らせの中から進め直されると一覧が途中で書き換わる。
            if (_advancing)
            {
                throw new InvalidOperationException("Advance must not be called while ticks are being applied");
            }

            if (_effects.Count == 0)
            {
                return;
            }

            if (Health.IsDead)
            {
                Clear();
                return;
            }

            _ticks.Clear();
            _ended.Clear();
            _effects.Tick(deltaSeconds, _ticks, _ended);
            _advancing = true;
            try
            {
                for (var i = 0; i < _ticks.Count && !Health.IsDead; i++)
                {
                    _applyTick(_ticks[i]);
                }

                // 当てる手の中で Clear されても、ここで終えた種類はもう一覧に無いので、終わりの知らせは 1 度ずつになる。
                for (var i = 0; i < _ended.Count; i++)
                {
                    Ended?.Invoke(_ended[i]);
                }
            }
            finally
            {
                _advancing = false;
            }

            if (Health.IsDead)
            {
                Clear();
            }
        }

        public void Clear()
        {
            if (_effects.Count == 0)
            {
                return;
            }

            _cleared.Clear();
            _effects.Clear(_cleared);
            foreach (var kindId in _cleared)
            {
                Ended?.Invoke(kindId);
            }
        }

        private void ApplyToHealth(StatusEffectTick tick)
        {
            Health.TakeDamage(tick.Damage);
        }
    }
}

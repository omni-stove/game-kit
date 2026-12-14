using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class StatSheet
    {
        private readonly Dictionary<string, float> _baseValues = new Dictionary<string, float>(StringComparer.Ordinal);
        private readonly List<ActiveStatModifier> _modifiers = new List<ActiveStatModifier>();

        public StatSheet(StatSheetSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            foreach (var stat in spec.Stats)
            {
                _baseValues.Add(stat.Id, stat.BaseValue);
            }
        }

        public StatSheetSpec Spec { get; }

        public event Action Changed;

        public IReadOnlyList<ActiveStatModifier> Modifiers => _modifiers;

        public float BaseValue(string statId)
        {
            return _baseValues[Spec.Require(statId).Id];
        }

        // 同じ種類のキャラクターでも育ち方で基礎が違うので、Spec の基礎の値を上書きできるようにする。
        public void SetBaseValue(string statId, float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, nameof(value) + " must be finite");
            }

            var id = Spec.Require(statId).Id;
            if (_baseValues[id] == value)
            {
                return;
            }

            _baseValues[id] = value;
            Changed?.Invoke();
        }

        public float Value(string statId)
        {
            var stat = Spec.Require(statId);
            var flat = 0f;
            var percent = 0f;
            var multiplier = 1f;
            foreach (var active in _modifiers)
            {
                var modifier = active.Modifier;
                if (!string.Equals(modifier.StatId, stat.Id, StringComparison.Ordinal))
                {
                    continue;
                }

                switch (modifier.Kind)
                {
                    case StatModifierKind.Flat:
                        flat += modifier.Value;
                        break;
                    case StatModifierKind.PercentAdd:
                        percent += modifier.Value;
                        break;
                    case StatModifierKind.Multiply:
                        multiplier *= modifier.Value;
                        break;
                }
            }

            return Spec.Compute(stat, _baseValues[stat.Id], flat, percent, multiplier);
        }

        // 端数を切り上げず切り捨てるのは、補正で 1 に届かない分を整数の上限に足さないため。
        public int Points(string statId)
        {
            var value = Value(statId);
            return value <= 0f ? 0 : value >= int.MaxValue ? int.MaxValue : (int)Math.Floor(value);
        }

        // Changed の受け手を写さないのは、写しで試した変更を元の受け手へ知らせないため。
        public StatSheet Clone()
        {
            var copy = new StatSheet(Spec);
            foreach (var pair in _baseValues)
            {
                copy._baseValues[pair.Key] = pair.Value;
            }

            foreach (var active in _modifiers)
            {
                copy._modifiers.Add(new ActiveStatModifier(active.Modifier) { RemainingSeconds = active.RemainingSeconds });
            }

            return copy;
        }

        // 出どころ・ステータス・種類が同じ補正は重ねずに置き換え、時間も付け直す。同じ強化を何度受けても 1 つ分しか効かせないため。
        public ActiveStatModifier Apply(StatModifier modifier)
        {
            if (modifier == null)
            {
                throw new ArgumentNullException(nameof(modifier));
            }

            Spec.Require(modifier.StatId);
            var active = Find(modifier.SourceId, modifier.StatId, modifier.Kind);
            if (active == null)
            {
                active = new ActiveStatModifier(modifier);
                _modifiers.Add(active);
            }
            else
            {
                active.Modifier = modifier;
                active.RemainingSeconds = modifier.DurationSeconds;
            }

            Changed?.Invoke();
            return active;
        }

        public bool HasSource(string sourceId)
        {
            var id = SpecGuard.ReferenceId(sourceId);
            foreach (var active in _modifiers)
            {
                if (string.Equals(active.Modifier.SourceId, id, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        public int RemoveSource(string sourceId)
        {
            var id = SpecLists.Id(sourceId, nameof(sourceId));
            var removed = _modifiers.RemoveAll(active => string.Equals(active.Modifier.SourceId, id, StringComparison.Ordinal));
            if (removed > 0)
            {
                Changed?.Invoke();
            }

            return removed;
        }

        public void Clear()
        {
            if (_modifiers.Count == 0)
            {
                return;
            }

            _modifiers.Clear();
            Changed?.Invoke();
        }

        public void Tick(float deltaSeconds, ICollection<StatModifier> expired)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            if (expired == null)
            {
                throw new ArgumentNullException(nameof(expired));
            }

            var removed = false;
            for (var i = 0; i < _modifiers.Count;)
            {
                var active = _modifiers[i];
                if (!active.Modifier.Expires)
                {
                    i++;
                    continue;
                }

                active.RemainingSeconds = Math.Max(0f, active.RemainingSeconds - deltaSeconds);
                if (active.RemainingSeconds > 0f)
                {
                    i++;
                    continue;
                }

                _modifiers.RemoveAt(i);
                expired.Add(active.Modifier);
                removed = true;
            }

            if (removed)
            {
                Changed?.Invoke();
            }
        }

        private ActiveStatModifier Find(string sourceId, string statId, StatModifierKind kind)
        {
            foreach (var active in _modifiers)
            {
                var modifier = active.Modifier;
                if (modifier.Kind == kind
                    && string.Equals(modifier.SourceId, sourceId, StringComparison.Ordinal)
                    && string.Equals(modifier.StatId, statId, StringComparison.Ordinal))
                {
                    return active;
                }
            }

            return null;
        }
    }
}

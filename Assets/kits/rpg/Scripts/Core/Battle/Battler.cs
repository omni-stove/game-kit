using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 仲間の HP と MP は PartyMember に書き、戦闘の後もそのまま残す。敵の分と状態異常は戦闘の中だけで持ち、戦闘の後も残る状態異常は Battle が Game.Ailments と写し合う。
    public sealed class Battler
    {
        private readonly BattleSpec _spec;
        private readonly IReadOnlyList<ElementRate> _rates;
        private readonly StatusEffects _startEffects = new StatusEffects();
        private readonly StatusEffects _endEffects = new StatusEffects();
        private readonly int _enemyMaxHp;
        private readonly int _enemyMaxMp;
        private int _enemyHp;
        private int _enemyMp;

        private Battler(string id, BattleSide side, StatSheet stats, BattleSpec spec, IReadOnlyList<ElementRate> rates)
        {
            Id = id;
            Side = side;
            Stats = stats;
            _spec = spec;
            _rates = rates;
        }

        private Battler(string id, PartyMember member, BattleSpec spec)
            : this(id, BattleSide.Party, member.Stats, spec, spec.FindMember(member.Id)?.ElementRates ?? Array.Empty<ElementRate>())
        {
            Member = member;
        }

        private Battler(string id, EnemySpec enemy, Content content, BattleSpec spec)
            : this(id, BattleSide.Troop, EnemyStats(content, enemy), spec, spec.FindEnemy(enemy.Id)?.ElementRates ?? Array.Empty<ElementRate>())
        {
            Enemy = enemy;

            // HP の上限が 0 の敵は出た時点で倒れていて、戦わずに勝ってしまうので 1 を下限にする。
            _enemyMaxHp = Math.Max(1, Points(Stats, content.Rules.HpStatId));
            _enemyMaxMp = Points(Stats, content.Rules.MpStatId);
            _enemyHp = _enemyMaxHp;
            _enemyMp = _enemyMaxMp;
        }

        public string Id { get; }

        public BattleSide Side { get; }

        public PartyMember Member { get; }

        public EnemySpec Enemy { get; }

        public StatSheet Stats { get; }

        public int Hp => Member?.Hp ?? _enemyHp;

        public int Mp => Member?.Mp ?? _enemyMp;

        public int MaxHp => Member?.MaxHp ?? _enemyMaxHp;

        public int MaxMp => Member?.MaxMp ?? _enemyMaxMp;

        public bool IsDown => Hp == 0;

        public float HpFraction => MaxHp == 0 ? 0f : (float)Hp / MaxHp;

        public bool Guarding { get; internal set; }

        public IReadOnlyList<string> StatusIds
        {
            get
            {
                var ids = new List<string>(_startEffects.Count + _endEffects.Count);
                foreach (var effect in _startEffects.Active)
                {
                    ids.Add(effect.KindId);
                }

                foreach (var effect in _endEffects.Active)
                {
                    ids.Add(effect.KindId);
                }

                return ids;
            }
        }

        public bool HasStatus(string statusId)
        {
            return _startEffects.Has(statusId) || _endEffects.Has(statusId);
        }

        public float RateOf(string elementId)
        {
            return BattleSpecParts.RateOf(_rates, elementId);
        }

        internal static Battler ForMember(string id, PartyMember member, BattleSpec spec)
        {
            return new Battler(id, member, spec);
        }

        internal static Battler ForEnemy(string id, EnemySpec enemy, Content content, BattleSpec spec)
        {
            return new Battler(id, enemy, content, spec);
        }

        // 実際に減った分を返し、倒れた相手に残りの HP より大きな数を出さないようにする。
        internal int TakeDamage(int amount)
        {
            var taken = Math.Min(Hp, Math.Max(0, amount));
            SetHp(Hp - taken);
            return taken;
        }

        internal int Restore(int amount)
        {
            var healed = Math.Min(MaxHp - Hp, Math.Max(0, amount));
            SetHp(Hp + healed);
            return healed;
        }

        internal void SpendMp(int amount)
        {
            if (Member != null)
            {
                Member.SetMp(Mp - amount);
            }
            else
            {
                _enemyMp = Math.Max(0, _enemyMp - amount);
            }
        }

        internal void Afflict(BattleStatusSpec status)
        {
            Afflict(status, status.Effect);
        }

        internal void Afflict(BattleStatusSpec status, StatusEffectSpec effect)
        {
            // 同じ状態異常が両方の時機に残ると 1 ターンに 2 度効くので、付け直す前にもう片方から外す。
            Other(status.Phase).Remove(status.Id);
            EffectsAt(status.Phase).Afflict(effect, null, null);
        }

        internal float RemainingSeconds(string statusId)
        {
            return Math.Max(_startEffects.RemainingSeconds(statusId), _endEffects.RemainingSeconds(statusId));
        }

        internal bool Cure(string statusId)
        {
            var start = _startEffects.Remove(statusId);
            var end = _endEffects.Remove(statusId);
            return start || end;
        }

        internal string SkippingStatus()
        {
            foreach (var id in StatusIds)
            {
                if (_spec.FindStatus(id)?.SkipsTurn == true)
                {
                    return id;
                }
            }

            return null;
        }

        internal void TickStatuses(BattleStatusPhase phase, ICollection<StatusEffectTick> ticks, ICollection<string> ended)
        {
            EffectsAt(phase).Tick(BattleStatusSpec.SecondsPerTurn, ticks, ended);
        }

        internal void ClearStatuses(ICollection<string> ended)
        {
            _startEffects.Clear(ended);
            _endEffects.Clear(ended);
        }

        private static StatSheet EnemyStats(Content content, EnemySpec enemy)
        {
            var stats = new StatSheet(content.Stats);
            foreach (var value in enemy.Stats)
            {
                stats.SetBaseValue(value.StatId, value.Value);
            }

            return stats;
        }

        private static int Points(StatSheet stats, string statId)
        {
            var value = stats.Value(statId);
            return value <= 0f ? 0 : value >= int.MaxValue ? int.MaxValue : (int)Math.Floor(value);
        }

        private StatusEffects EffectsAt(BattleStatusPhase phase)
        {
            return phase == BattleStatusPhase.TurnStart ? _startEffects : _endEffects;
        }

        private StatusEffects Other(BattleStatusPhase phase)
        {
            return phase == BattleStatusPhase.TurnStart ? _endEffects : _startEffects;
        }

        private void SetHp(int value)
        {
            if (Member != null)
            {
                Member.SetHp(value);
            }
            else
            {
                _enemyHp = Math.Max(0, Math.Min(_enemyMaxHp, value));
            }
        }
    }
}

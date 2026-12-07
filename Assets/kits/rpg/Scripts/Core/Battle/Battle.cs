using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 生きている仲間すべての指示が揃ってから 1 ラウンドをまとめて進める。乱数は種から作る 1 本だけを使い、同じ種と同じ指示なら同じ出来事の列になる。
    public sealed class Battle
    {
        private readonly List<Battler> _battlers = new List<Battler>();
        private readonly List<Battler> _party = new List<Battler>();
        private readonly List<Battler> _troop = new List<Battler>();
        private readonly List<BattleEvent> _events = new List<BattleEvent>();
        private readonly Dictionary<string, BattleChoice> _choices = new Dictionary<string, BattleChoice>(StringComparer.Ordinal);
        private readonly Dictionary<string, EnemyActionSpec> _plans = new Dictionary<string, EnemyActionSpec>(StringComparer.Ordinal);
        private readonly Random _random;
        private readonly TurnOrder _order;
        private List<BattleEvent> _roundEvents;

        public Battle(Game game, TroopSpec troop, BattleSpec spec, int seed)
        {
            Game = game ?? throw new ArgumentNullException(nameof(game));
            Troop = troop ?? throw new ArgumentNullException(nameof(troop));
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Seed = seed;
            spec.Check(game.Content);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var member in game.Party.Members)
            {
                ids.Add(member.Id);
                Add(Battler.ForMember(member.Id, member, spec), _party);
            }

            if (!_party.Exists(b => !b.IsDown))
            {
                throw new ArgumentException("the party has no member who can fight", nameof(game));
            }

            TakeAilments();

            for (var i = 0; i < troop.EnemyIds.Count; i++)
            {
                var enemy = game.Content.FindEnemy(troop.EnemyIds[i]) ?? throw new ArgumentException("the troop uses the enemy '" + troop.EnemyIds[i] + "', which is not in the enemies", nameof(troop));
                Add(Battler.ForEnemy(UniqueId(ids, enemy.Id, i + 1), enemy, game.Content, spec), _troop);
            }

            _random = new Random(seed);
            _order = new TurnOrder(spec.TurnOrder, _random.Next());
            foreach (var battler in _battlers)
            {
                _order.Join(battler.Id, battler.Stats);
            }

            Battlers = _battlers.AsReadOnly();
            PartyBattlers = _party.AsReadOnly();
            TroopBattlers = _troop.AsReadOnly();
            Events = _events.AsReadOnly();
        }

        public event Action<BattleEvent> Happened;

        public event Action<BattleOutcome> Ended;

        public Game Game { get; }

        public TroopSpec Troop { get; }

        public BattleSpec Spec { get; }

        public int Seed { get; }

        public int Round { get; private set; }

        public BattleOutcome Outcome { get; private set; }

        public bool IsOver => Outcome != BattleOutcome.Ongoing;

        public IReadOnlyList<Battler> Battlers { get; }

        public IReadOnlyList<Battler> PartyBattlers { get; }

        public IReadOnlyList<Battler> TroopBattlers { get; }

        public IReadOnlyList<BattleEvent> Events { get; }

        public IReadOnlyList<string> AwaitingChoice
        {
            get
            {
                var ids = new List<string>();
                if (IsOver)
                {
                    return ids;
                }

                foreach (var battler in _party)
                {
                    if (!battler.IsDown && !_choices.ContainsKey(battler.Id))
                    {
                        ids.Add(battler.Id);
                    }
                }

                return ids;
            }
        }

        public bool CanRunRound => !IsOver && AwaitingChoice.Count == 0;

        public Battler Find(string battlerId)
        {
            return SpecLists.FindById(_battlers, b => b.Id, battlerId);
        }

        public BattleChoice ChoiceOf(string battlerId)
        {
            return battlerId != null && _choices.TryGetValue(battlerId, out var choice) ? choice : null;
        }

        // 選び直しは上書きにして、指示を決める画面で戻って選び直せるようにする。
        public BattleChoiceResult Choose(string battlerId, BattleChoice choice)
        {
            if (choice == null)
            {
                throw new ArgumentNullException(nameof(choice));
            }

            var result = Check(battlerId, choice);
            if (result == BattleChoiceResult.Accepted)
            {
                _choices[battlerId] = choice;
            }

            return result;
        }

        public bool Withdraw(string battlerId)
        {
            return battlerId != null && !IsOver && _choices.Remove(battlerId);
        }

        public IReadOnlyList<BattleEvent> RunRound()
        {
            if (IsOver)
            {
                throw new InvalidOperationException("the battle is already over (" + Outcome + ")");
            }

            if (!CanRunRound)
            {
                throw new InvalidOperationException("the members " + string.Join(", ", AwaitingChoice) + " have not chosen what to do");
            }

            _roundEvents = new List<BattleEvent>();
            Round++;
            Emit(BattleEventKind.RoundStarted);
            Plan();
            _order.StartRound();
            while (!IsOver && _order.TryNext(out var id))
            {
                var battler = Find(id);
                if (!battler.IsDown)
                {
                    TakeTurn(battler);
                }
            }

            foreach (var battler in _battlers)
            {
                battler.Guarding = false;
            }

            _choices.Clear();
            _plans.Clear();
            var happened = _roundEvents;
            _roundEvents = null;
            return happened;
        }

        private static string UniqueId(HashSet<string> ids, string enemyId, int number)
        {
            var id = enemyId + "#" + number;
            while (!ids.Add(id))
            {
                id += "'";
            }

            return id;
        }

        private void Add(Battler battler, List<Battler> side)
        {
            _battlers.Add(battler);
            side.Add(battler);
        }

        private BattleChoiceResult Check(string battlerId, BattleChoice choice)
        {
            if (IsOver)
            {
                return BattleChoiceResult.BattleOver;
            }

            var battler = Find(battlerId);
            if (battler == null)
            {
                return BattleChoiceResult.UnknownBattler;
            }

            if (battler.Side != BattleSide.Party)
            {
                return BattleChoiceResult.NotAMember;
            }

            if (battler.IsDown)
            {
                return BattleChoiceResult.Down;
            }

            switch (choice.Command)
            {
                case BattleCommand.Attack:
                    return CheckTarget(battler, Spec.Attack, choice.TargetId);
                case BattleCommand.Skill:
                    return CheckSkill(battler, choice);
                case BattleCommand.Item:
                    return CheckItem(battler, choice);
                case BattleCommand.Guard:
                case BattleCommand.Escape:
                    return BattleChoiceResult.Accepted;
                default:
                    throw new ArgumentOutOfRangeException(nameof(choice), choice.Command, "unknown battle command");
            }
        }

        private BattleChoiceResult CheckSkill(Battler battler, BattleChoice choice)
        {
            var skill = Spec.FindSkill(choice.UseId);
            if (skill == null || !Knows(battler.Member.Spec, choice.UseId))
            {
                return BattleChoiceResult.UnknownSkill;
            }

            if (MpCostOf(choice.UseId) > battler.Mp)
            {
                return BattleChoiceResult.NotEnoughMp;
            }

            return CheckTarget(battler, skill.Effect, choice.TargetId);
        }

        private BattleChoiceResult CheckItem(Battler battler, BattleChoice choice)
        {
            var item = Spec.FindItem(choice.UseId);
            if (item == null)
            {
                return BattleChoiceResult.UnknownItem;
            }

            // 同じラウンドに何人もが同じ道具を選んだときに、持っている数より多く使わせないため。
            if (Game.Inventory.CountOf(choice.UseId) - ChosenCount(choice.UseId, battler.Id) < 1)
            {
                return BattleChoiceResult.NoItemLeft;
            }

            return CheckTarget(battler, item.Effect, choice.TargetId);
        }

        private static bool Knows(MemberSpec member, string skillId)
        {
            foreach (var id in member.SkillIds)
            {
                if (string.Equals(id, skillId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private BattleChoiceResult CheckTarget(Battler user, BattleEffectSpec effect, string targetId)
        {
            if (targetId.Length == 0)
            {
                return BattleChoiceResult.Accepted;
            }

            // 全体や自分に効く技に対象を書いても読まれないので、取り違えとして断る。
            if (!effect.TargetsOne)
            {
                return BattleChoiceResult.InvalidTarget;
            }

            var target = Find(targetId);
            if (target == null || target.IsDown || target.Side != SideOf(user, effect))
            {
                return BattleChoiceResult.InvalidTarget;
            }

            return BattleChoiceResult.Accepted;
        }

        private int ChosenCount(string itemId, string exceptBattlerId)
        {
            var count = 0;
            foreach (var pair in _choices)
            {
                if (pair.Value.Command == BattleCommand.Item
                    && string.Equals(pair.Value.UseId, itemId, StringComparison.Ordinal)
                    && !string.Equals(pair.Key, exceptBattlerId, StringComparison.Ordinal))
                {
                    count++;
                }
            }

            return count;
        }

        private int MpCostOf(string skillId)
        {
            return Game.Content.FindSkill(skillId)?.MpCost ?? 0;
        }

        // 敵の行動はラウンドの初めに決め、防御をそのラウンドの先に動く相手の攻撃にも効かせる。
        private void Plan()
        {
            foreach (var battler in _party)
            {
                if (!battler.IsDown && ChoiceOf(battler.Id)?.Command == BattleCommand.Guard)
                {
                    battler.Guarding = true;
                }
            }

            foreach (var enemy in _troop)
            {
                if (enemy.IsDown)
                {
                    continue;
                }

                var action = PickAction(enemy);
                _plans[enemy.Id] = action;
                if (action?.Command == BattleCommand.Guard)
                {
                    enemy.Guarding = true;
                }
            }
        }

        private EnemyActionSpec PickAction(Battler enemy)
        {
            var spec = Spec.FindEnemy(enemy.Enemy.Id);
            if (spec == null)
            {
                return null;
            }

            var candidates = new List<EnemyActionSpec>();
            var total = 0d;
            foreach (var action in spec.Actions)
            {
                if (!action.Allows(enemy.HpFraction, Round))
                {
                    continue;
                }

                if (action.Command == BattleCommand.Skill && MpCostOf(action.SkillId) > enemy.Mp)
                {
                    continue;
                }

                candidates.Add(action);
                total += action.Weight;
            }

            if (candidates.Count == 0)
            {
                return null;
            }

            var point = _random.NextDouble() * total;
            var reached = 0d;
            foreach (var action in candidates)
            {
                reached += action.Weight;
                if (point < reached)
                {
                    return action;
                }
            }

            // 重みを足し直した合計の丸めの差で、最後の候補をわずかに越えることがある。
            return candidates[candidates.Count - 1];
        }

        private void TakeTurn(Battler battler)
        {
            Emit(BattleEventKind.TurnStarted, battler.Id);

            // 眠りのように動けなくする状態異常は、そのターンを終えて外れたときにも 1 回は効かせたいので、時間を進める前に見る。
            var skipping = battler.SkippingStatus();
            TickStatuses(battler, BattleStatusPhase.TurnStart);
            if (CheckEnd() || battler.IsDown)
            {
                return;
            }

            if (skipping != null)
            {
                Emit(BattleEventKind.TurnSkipped, battler.Id, null, skipping);
            }
            else if (battler.Side == BattleSide.Party)
            {
                Act(battler, ChoiceOf(battler.Id) ?? BattleChoice.Guard());
            }
            else
            {
                ActAsEnemy(battler);
            }

            if (CheckEnd() || battler.IsDown)
            {
                return;
            }

            TickStatuses(battler, BattleStatusPhase.TurnEnd);
            CheckEnd();
        }

        private void TickStatuses(Battler battler, BattleStatusPhase phase)
        {
            var ticks = new List<StatusEffectTick>();
            var ended = new List<string>();
            battler.TickStatuses(phase, ticks, ended);
            foreach (var tick in ticks)
            {
                if (battler.IsDown)
                {
                    break;
                }

                var taken = battler.TakeDamage(tick.Damage);
                Emit(BattleEventKind.StatusDamaged, null, battler.Id, tick.KindId, taken);
                if (battler.IsDown)
                {
                    Defeat(battler);
                }
            }

            foreach (var id in ended)
            {
                Emit(BattleEventKind.StatusEnded, null, battler.Id, id);
            }
        }

        private void Act(Battler battler, BattleChoice choice)
        {
            switch (choice.Command)
            {
                case BattleCommand.Attack:
                    Emit(BattleEventKind.Attacked, battler.Id);
                    Apply(battler, Spec.Attack, choice.TargetId);
                    break;
                case BattleCommand.Skill:
                    UseSkill(battler, choice.UseId, choice.TargetId);
                    break;
                case BattleCommand.Item:
                    UseItem(battler, choice.UseId, choice.TargetId);
                    break;
                case BattleCommand.Guard:
                    Emit(BattleEventKind.Guarded, battler.Id);
                    break;
                case BattleCommand.Escape:
                    TryEscape(battler);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(choice), choice.Command, "unknown battle command");
            }
        }

        private void ActAsEnemy(Battler enemy)
        {
            _plans.TryGetValue(enemy.Id, out var action);
            if (action == null || action.Command == BattleCommand.Attack)
            {
                Emit(BattleEventKind.Attacked, enemy.Id);
                Apply(enemy, Spec.Attack, null);
            }
            else if (action.Command == BattleCommand.Skill)
            {
                UseSkill(enemy, action.SkillId, null);
            }
            else
            {
                Emit(BattleEventKind.Guarded, enemy.Id);
            }
        }

        // 選んだ後に MP や道具が減っていたら、使わずにそのターンを失う。
        private void UseSkill(Battler user, string skillId, string targetId)
        {
            var cost = MpCostOf(skillId);
            if (cost > user.Mp)
            {
                Emit(BattleEventKind.ActionFailed, user.Id, null, skillId);
                return;
            }

            user.SpendMp(cost);
            Emit(BattleEventKind.SkillUsed, user.Id, null, skillId, cost);
            Apply(user, Spec.FindSkill(skillId).Effect, targetId);
        }

        private void UseItem(Battler user, string itemId, string targetId)
        {
            if (Game.Inventory.Remove(itemId, 1) < 1)
            {
                Emit(BattleEventKind.ActionFailed, user.Id, null, itemId);
                return;
            }

            Emit(BattleEventKind.ItemUsed, user.Id, null, itemId, 1);
            Apply(user, Spec.FindItem(itemId).Effect, targetId);
        }

        private void TryEscape(Battler battler)
        {
            if (_random.NextDouble() < Spec.EscapeChance)
            {
                Emit(BattleEventKind.Escaped, battler.Id);
                Finish(BattleOutcome.Escaped);
            }
            else
            {
                Emit(BattleEventKind.EscapeFailed, battler.Id);
            }
        }

        private void Apply(Battler user, BattleEffectSpec effect, string targetId)
        {
            var targets = TargetsOf(user, effect, targetId);
            if (targets.Count == 0)
            {
                Emit(BattleEventKind.ActionFailed, user.Id);
                return;
            }

            foreach (var target in targets)
            {
                if (target.IsDown)
                {
                    continue;
                }

                switch (effect.Kind)
                {
                    case BattleEffectKind.Damage:
                        Strike(user, target, effect);
                        break;
                    case BattleEffectKind.Heal:
                        Emit(BattleEventKind.Healed, user.Id, target.Id, null, target.Restore(BattleFormula.Heal(effect, StatOf(user, effect))));
                        break;
                    case BattleEffectKind.Afflict:
                        break;
                    case BattleEffectKind.Cure:
                        if (target.Cure(effect.StatusId))
                        {
                            Emit(BattleEventKind.StatusCured, user.Id, target.Id, effect.StatusId);
                        }

                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(effect), effect.Kind, "unknown battle effect kind");
                }

                if (effect.Kind != BattleEffectKind.Cure)
                {
                    TryAfflict(user, target, effect);
                }
            }
        }

        private void Strike(Battler user, Battler target, BattleEffectSpec effect)
        {
            var hit = BattleFormula.Damage(
                Spec.Formula,
                effect,
                StatOf(user, effect),
                target.Stats.Value(Spec.Formula.DefenseStatId),
                target.RateOf(effect.ElementId),
                target.Guarding,
                _random.NextDouble(),
                _random.NextDouble());
            var taken = target.TakeDamage(hit.Amount);
            Emit(BattleEventKind.Damaged, user.Id, target.Id, effect.ElementId, taken, hit.Critical);
            if (target.IsDown)
            {
                Defeat(target);
            }
        }

        private void TryAfflict(Battler user, Battler target, BattleEffectSpec effect)
        {
            if (effect.StatusId.Length == 0 || target.IsDown)
            {
                return;
            }

            // 必ず効く技で乱数を引かないのは、確率を書き足しただけで後の乱数の並びがずれないようにするため。
            if (effect.StatusChance < 1f && _random.NextDouble() >= effect.StatusChance)
            {
                Emit(BattleEventKind.StatusResisted, user.Id, target.Id, effect.StatusId);
                return;
            }

            target.Afflict(Spec.FindStatus(effect.StatusId));
            Emit(BattleEventKind.StatusAfflicted, user.Id, target.Id, effect.StatusId);
        }

        private float StatOf(Battler user, BattleEffectSpec effect)
        {
            return user.Stats.Value(effect.StatId.Length > 0 ? effect.StatId : Spec.Formula.AttackStatId);
        }

        private static BattleSide Opposite(BattleSide side)
        {
            return side == BattleSide.Party ? BattleSide.Troop : BattleSide.Party;
        }

        private static BattleSide SideOf(Battler user, BattleEffectSpec effect)
        {
            return effect.TargetsFoes ? Opposite(user.Side) : user.Side;
        }

        private List<Battler> TargetsOf(Battler user, BattleEffectSpec effect, string targetId)
        {
            var targets = new List<Battler>();
            if (effect.Target == BattleTarget.Self)
            {
                targets.Add(user);
                return targets;
            }

            var side = SideOf(user, effect) == BattleSide.Party ? _party : _troop;
            var living = side.FindAll(b => !b.IsDown);
            if (!effect.TargetsOne)
            {
                return living;
            }

            if (living.Count == 0)
            {
                return targets;
            }

            var chosen = Find(targetId);
            if (chosen != null && !chosen.IsDown && living.Contains(chosen))
            {
                targets.Add(chosen);
            }
            else if (user.Side == BattleSide.Troop)
            {
                targets.Add(living[_random.Next(living.Count)]);
            }
            else
            {
                // 選んだ相手が先に倒れたときは、並びの先頭の生きている相手に向け直してターンを無駄にさせない。
                targets.Add(living[0]);
            }

            return targets;
        }

        private void Defeat(Battler battler)
        {
            var ended = new List<string>();
            battler.ClearStatuses(ended);
            battler.Guarding = false;
            Emit(BattleEventKind.Defeated, null, battler.Id);
            foreach (var id in ended)
            {
                Emit(BattleEventKind.StatusEnded, null, battler.Id, id);
            }
        }

        private bool CheckEnd()
        {
            if (IsOver)
            {
                return true;
            }

            if (!_troop.Exists(b => !b.IsDown))
            {
                Win();
                return true;
            }

            if (!_party.Exists(b => !b.IsDown))
            {
                Emit(BattleEventKind.Lost);
                Finish(BattleOutcome.Lost);
                return true;
            }

            return false;
        }

        // 経験値は倒れずに残った仲間それぞれに、倒した敵の合計をそのまま配る。
        private void Win()
        {
            Emit(BattleEventKind.Won);
            long experience = 0;
            var money = 0L;
            foreach (var enemy in _troop)
            {
                experience += enemy.Enemy.Experience;
                money += enemy.Enemy.Money;
            }

            var gained = Game.AddMoney((int)Math.Min(money, int.MaxValue));
            Emit(BattleEventKind.MoneyGained, null, null, null, gained);

            foreach (var battler in _party)
            {
                if (battler.IsDown)
                {
                    continue;
                }

                var levels = battler.Member.AddExperience(experience);
                Emit(BattleEventKind.ExperienceGained, null, battler.Id, null, (int)Math.Min(experience, int.MaxValue));
                if (levels > 0)
                {
                    Emit(BattleEventKind.LeveledUp, null, battler.Id, null, battler.Member.Level);
                }
            }

            foreach (var enemy in _troop)
            {
                var drops = Spec.FindEnemy(enemy.Enemy.Id)?.Drops;
                if (drops == null)
                {
                    continue;
                }

                foreach (var drop in LootRoll.Roll(drops, _random))
                {
                    var added = Game.Inventory.Add(drop.ItemId, drop.Count);
                    if (added > 0)
                    {
                        Emit(BattleEventKind.ItemGained, enemy.Id, null, drop.ItemId, added);
                    }

                    // 持ちきれない分を黙って捨てると、落としたのに手に入らなかったことが見えないので出来事にする。
                    if (added < drop.Count)
                    {
                        Emit(BattleEventKind.ItemDiscarded, enemy.Id, null, drop.ItemId, drop.Count - added);
                    }
                }
            }

            Finish(BattleOutcome.Won);
        }

        // 戦闘の外でかかったままの状態異常を、残りのターンのまま戦闘へ持ち込む。この戦闘の決まりに無い状態異常は Game.Ailments に残して触らない。
        private void TakeAilments()
        {
            foreach (var battler in _party)
            {
                if (battler.IsDown)
                {
                    continue;
                }

                foreach (var effect in Game.Ailments.ActiveOf(battler.Member.Id))
                {
                    var status = Spec.FindStatus(effect.KindId);
                    if (status != null)
                    {
                        battler.Afflict(status, status.EffectFor(BattleStatusSpec.TurnsOf(effect.RemainingSeconds)));
                    }
                }
            }
        }

        // 戦闘の中で治った・切れた・倒れて外れた状態異常を Game.Ailments からも外し、戦闘の後も残るものだけを残りのターンのまま写す。
        private void LeaveAilments()
        {
            var ailments = Game.Ailments;
            foreach (var battler in _party)
            {
                var memberId = battler.Member.Id;
                foreach (var status in Spec.Statuses)
                {
                    if (ailments.Has(memberId, status.Id))
                    {
                        ailments.Of(memberId).Remove(status.Id);
                    }
                }

                foreach (var id in battler.StatusIds)
                {
                    var status = Spec.FindStatus(id);
                    if (status != null && status.StaysAfterBattle)
                    {
                        ailments.Of(memberId).Afflict(status.EffectFor(BattleStatusSpec.TurnsOf(battler.RemainingSeconds(id))), null, null);
                    }
                }
            }
        }

        private void Finish(BattleOutcome outcome)
        {
            Outcome = outcome;
            LeaveAilments();
            foreach (var battler in _battlers)
            {
                battler.Guarding = false;
                battler.ClearStatuses(null);
            }

            Ended?.Invoke(outcome);
        }

        private void Emit(BattleEventKind kind, string actorId = null, string targetId = null, string id = null, int amount = 0, bool critical = false)
        {
            var happened = new BattleEvent(kind, Round, actorId, targetId, id, amount, critical);
            _events.Add(happened);
            _roundEvents?.Add(happened);
            Happened?.Invoke(happened);
        }
    }
}

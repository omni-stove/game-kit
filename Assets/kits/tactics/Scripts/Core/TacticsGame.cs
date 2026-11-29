using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Tactics.Core
{
    // 進行を Unity に依存させないのは、EditMode のテストと dotnet のテストで同じ規則を描画も入力も無しに進めるため。
    // 規則に背く操作は例外にせず false を返して何も変えない。カーソルで選べるマスを全部確かめてから呼ばせると、表示の側に規則を写すことになるため。
    // null や別の試合のユニットを渡すのは呼ぶ側の誤りなので、そちらは例外にする。
    public sealed class TacticsGame
    {
        private readonly ITacticsPlanner _planner;
        private readonly TacticsUnit[] _units;
        private bool _started;

        public TacticsGame(TacticsContent content, ITacticsPlanner planner)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            _planner = planner ?? throw new ArgumentNullException(nameof(planner));
            Board = new TacticsBoard(content.Map, content.Terrain);

            var placements = content.Map.Units;
            _units = new TacticsUnit[placements.Count];
            for (var i = 0; i < placements.Count; i++)
            {
                var placement = placements[i];
                _units[i] = new TacticsUnit(i, content.Units.Find(placement.UnitId), placement.Team, placement.Cell);
            }

            Units = new ReadOnlyCollection<TacticsUnit>(_units);
        }

        public event Action<TacticsPhase, int> PhaseStarted;

        public event Action<TacticsUnit, IReadOnlyList<TacticsCell>> UnitMoved;

        public event Action<TacticsStrike> UnitAttacked;

        public event Action<TacticsUnit> UnitKilled;

        public event Action<TacticsOutcome> Ended;

        public TacticsContent Content { get; }

        public TacticsRulesSpec Rules => Content.Rules;

        public TacticsBoard Board { get; }

        // 地図の units と同じ順。TacticsUnit.Index がこの並びの位置になる。
        public IReadOnlyList<TacticsUnit> Units { get; }

        public TacticsPhase Phase { get; private set; }

        public int Turn { get; private set; }

        public TacticsOutcome Outcome { get; private set; }

        public bool IsStarted => _started;

        public bool IsRunning => _started && Phase != TacticsPhase.Ended;

        public void Start()
        {
            if (_started)
            {
                throw new InvalidOperationException("the game has already started");
            }

            _started = true;
            Outcome = TacticsOutcome.None;
            BeginPhase(TacticsPhase.Player, 1);
        }

        public TacticsUnit UnitAt(TacticsCell cell)
        {
            foreach (var unit in _units)
            {
                if (!unit.IsDead && unit.Cell == cell)
                {
                    return unit;
                }
            }

            return null;
        }

        public int AliveCount(TacticsTeam team)
        {
            var count = 0;
            foreach (var unit in _units)
            {
                if (unit.Team == team && !unit.IsDead)
                {
                    count++;
                }
            }

            return count;
        }

        // 行動済みかは見ない。敵フェーズの前に敵の届く範囲を見せるのにも使うため。
        public TacticsRange Reachable(TacticsUnit unit)
        {
            Check(unit, nameof(unit));
            if (unit.IsDead)
            {
                return TacticsPathing.Reachable(Board, unit.Cell, 0, unit.Team, new Dictionary<TacticsCell, TacticsTeam>());
            }

            return TacticsPathing.Reachable(Board, unit, _units);
        }

        public IReadOnlyList<TacticsUnit> TargetsFrom(TacticsUnit unit, TacticsCell cell)
        {
            Check(unit, nameof(unit));
            var targets = new List<TacticsUnit>();
            if (unit.IsDead)
            {
                return targets.AsReadOnly();
            }

            foreach (var other in _units)
            {
                if (other.Team != unit.Team && !other.IsDead && TacticsCombat.InRange(unit.Kind, cell, other.Cell))
                {
                    targets.Add(other);
                }
            }

            return targets.AsReadOnly();
        }

        public TacticsForecast Forecast(TacticsUnit attacker, TacticsCell from, TacticsUnit defender)
        {
            Check(attacker, nameof(attacker));
            Check(defender, nameof(defender));
            return TacticsCombat.Forecast(Rules, Board, attacker, from, defender);
        }

        public bool Move(TacticsUnit unit, TacticsCell destination, out IReadOnlyList<TacticsCell> path)
        {
            path = null;
            if (!CanCommand(unit) || unit.HasMoved)
            {
                return false;
            }

            var route = Reachable(unit).PathTo(destination);
            if (route == null)
            {
                return false;
            }

            Place(unit, route);
            path = route;
            return true;
        }

        // 取り消しでは UnitMoved を出さない。戻る道は歩いた経路ではなく、表示はその場で元のマスへ置き直せばよいため。
        public bool CancelMove(TacticsUnit unit)
        {
            if (!CanCommand(unit) || !unit.HasMoved)
            {
                return false;
            }

            var occupant = UnitAt(unit.OriginCell);
            if (occupant != null && occupant != unit)
            {
                return false;
            }

            unit.ReturnToOrigin();
            return true;
        }

        public bool Attack(TacticsUnit unit, TacticsUnit target)
        {
            Check(target, nameof(target));
            if (!CanCommand(unit) || !CanStrike(unit, target))
            {
                return false;
            }

            Strike(unit, target);
            unit.FinishAction();
            AfterPlayerAction();
            return true;
        }

        public bool Wait(TacticsUnit unit)
        {
            if (!CanCommand(unit))
            {
                return false;
            }

            unit.FinishAction();
            AfterPlayerAction();
            return true;
        }

        public bool EndPlayerPhase()
        {
            if (!IsRunning || Phase != TacticsPhase.Player)
            {
                return false;
            }

            BeginPhase(TacticsPhase.Enemy, Turn);
            return true;
        }

        // 敵を 1 体だけ動かす。1 体ずつ呼ばせるのは、表示が 1 体の移動と攻撃を見せ終えてから次を動かせるようにするため。
        // 最後の 1 体が動いたら、この呼び出しの中で次のターンの自軍フェーズを始める。
        public bool StepEnemy()
        {
            if (!IsRunning || Phase != TacticsPhase.Enemy)
            {
                return false;
            }

            var unit = NextEnemy();
            if (unit != null)
            {
                Act(unit, _planner.Plan(this, unit));
                if (!IsRunning)
                {
                    return true;
                }
            }

            if (NextEnemy() == null)
            {
                EndEnemyPhase();
            }

            return true;
        }

        // 背いた手は例外にせず待機として扱う。AI の 1 つの誤りで敵フェーズが進まなくなり、遊びが止まるのを避けるため。
        private void Act(TacticsUnit unit, TacticsPlan plan)
        {
            if (plan != null && plan.Destination != unit.Cell)
            {
                var route = Reachable(unit).PathTo(plan.Destination);
                if (route == null)
                {
                    unit.FinishAction();
                    return;
                }

                Place(unit, route);
            }

            if (plan != null && plan.HasTarget && Owns(plan.Target) && CanStrike(unit, plan.Target))
            {
                Strike(unit, plan.Target);
            }

            unit.FinishAction();
        }

        private TacticsUnit NextEnemy()
        {
            foreach (var unit in _units)
            {
                if (unit.Team == TacticsTeam.Enemy && !unit.IsDead && !unit.HasActed)
                {
                    return unit;
                }
            }

            return null;
        }

        private void EndEnemyPhase()
        {
            if (Rules.HasTurnLimit && Turn >= Rules.TurnLimit)
            {
                Finish(TacticsOutcome.TurnLimit);
                return;
            }

            BeginPhase(TacticsPhase.Player, Turn + 1);
        }

        private void AfterPlayerAction()
        {
            if (!IsRunning || !Rules.AutoEndTurn)
            {
                return;
            }

            foreach (var unit in _units)
            {
                if (unit.Team == TacticsTeam.Player && !unit.IsDead && !unit.HasActed)
                {
                    return;
                }
            }

            EndPlayerPhase();
        }

        private void BeginPhase(TacticsPhase phase, int turn)
        {
            Phase = phase;
            Turn = turn;
            var team = phase == TacticsPhase.Player ? TacticsTeam.Player : TacticsTeam.Enemy;
            foreach (var unit in _units)
            {
                if (unit.Team == team)
                {
                    unit.BeginPhase();
                }
            }

            PhaseStarted?.Invoke(phase, turn);
        }

        private void Place(TacticsUnit unit, IReadOnlyList<TacticsCell> route)
        {
            unit.MoveTo(route[route.Count - 1]);
            UnitMoved?.Invoke(unit, route);
        }

        private static bool CanStrike(TacticsUnit unit, TacticsUnit target)
        {
            return !unit.IsDead
                && !target.IsDead
                && target.Team != unit.Team
                && TacticsCombat.InRange(unit.Kind, unit.Cell, target.Cell);
        }

        private void Strike(TacticsUnit attacker, TacticsUnit defender)
        {
            var forecast = TacticsCombat.Forecast(Rules, Board, attacker, attacker.Cell, defender);
            Hit(attacker, defender, forecast.Damage, false);
            if (!IsRunning || defender.IsDead || !forecast.Counters)
            {
                return;
            }

            Hit(defender, attacker, forecast.CounterDamage, true);
        }

        private void Hit(TacticsUnit attacker, TacticsUnit defender, int damage, bool isCounter)
        {
            defender.Health.TakeDamage(damage);
            UnitAttacked?.Invoke(new TacticsStrike(attacker, defender, damage, isCounter));
            if (!defender.IsDead)
            {
                return;
            }

            UnitKilled?.Invoke(defender);
            if (AliveCount(TacticsTeam.Enemy) == 0)
            {
                Finish(TacticsOutcome.Won);
            }
            else if (AliveCount(TacticsTeam.Player) == 0)
            {
                Finish(TacticsOutcome.Defeated);
            }
        }

        private void Finish(TacticsOutcome outcome)
        {
            Outcome = outcome;
            Phase = TacticsPhase.Ended;
            Ended?.Invoke(outcome);
        }

        private bool CanCommand(TacticsUnit unit)
        {
            Check(unit, nameof(unit));
            return IsRunning
                && Phase == TacticsPhase.Player
                && unit.Team == TacticsTeam.Player
                && !unit.IsDead
                && !unit.HasActed;
        }

        private bool Owns(TacticsUnit unit)
        {
            return unit != null && unit.Index < _units.Length && ReferenceEquals(_units[unit.Index], unit);
        }

        private void Check(TacticsUnit unit, string name)
        {
            if (unit == null)
            {
                throw new ArgumentNullException(name);
            }

            if (!Owns(unit))
            {
                throw new ArgumentException("the unit is not in this game", name);
            }
        }
    }
}

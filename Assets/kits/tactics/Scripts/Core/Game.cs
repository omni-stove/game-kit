using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Navigation;

namespace Tactics.Core
{
    // 進行を Unity に依存させないのは、EditMode のテストと dotnet のテストで同じ規則を描画も入力も無しに進めるため。
    // 規則に背く操作は例外にせず false を返して何も変えない。カーソルで選べるマスを全部確かめてから呼ばせると、表示の側に規則を写すことになるため。
    // null や別の試合のユニットを渡すのは呼ぶ側の誤りなので、そちらは例外にする。
    public sealed class Game
    {
        private readonly IPlanner _planner;
        private readonly Unit[] _units;
        private bool _started;

        public Game(Content content, IPlanner planner)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            _planner = planner ?? throw new ArgumentNullException(nameof(planner));
            Board = new Board(content.Map, content.Terrain);

            var placements = content.Map.Units;
            _units = new Unit[placements.Count];
            for (var i = 0; i < placements.Count; i++)
            {
                var placement = placements[i];
                _units[i] = new Unit(i, content.Units.Find(placement.UnitId), placement.Team, placement.Cell);
            }

            Units = new ReadOnlyCollection<Unit>(_units);
        }

        public event Action<Phase, int> PhaseStarted;

        public event Action<Unit, IReadOnlyList<Cell>> UnitMoved;

        public event Action<Strike> UnitAttacked;

        public event Action<Unit> UnitKilled;

        public event Action<Outcome> Ended;

        public Content Content { get; }

        public RulesSpec Rules => Content.Rules;

        public Board Board { get; }

        // 地図の units と同じ順。Unit.Index がこの並びの位置になる。
        public IReadOnlyList<Unit> Units { get; }

        public Phase Phase { get; private set; }

        public int Turn { get; private set; }

        public Outcome Outcome { get; private set; }

        public bool IsStarted => _started;

        public bool IsRunning => _started && Phase != Phase.Ended;

        public void Start()
        {
            if (_started)
            {
                throw new InvalidOperationException("the game has already started");
            }

            _started = true;
            Outcome = Outcome.None;
            BeginPhase(Phase.Player, 1);
        }

        public Unit UnitAt(Cell cell)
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

        public int AliveCount(Faction team)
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
        public MoveRange Reachable(Unit unit)
        {
            Check(unit, nameof(unit));
            if (unit.IsDead)
            {
                return Pathing.Reachable(Board, unit.Cell, 0, unit.Team, new Dictionary<Cell, Faction>());
            }

            return Pathing.Reachable(Board, unit, _units);
        }

        public IReadOnlyList<Unit> TargetsFrom(Unit unit, Cell cell)
        {
            Check(unit, nameof(unit));
            var targets = new List<Unit>();
            if (unit.IsDead)
            {
                return targets.AsReadOnly();
            }

            foreach (var other in _units)
            {
                if (other.Team != unit.Team && !other.IsDead && Combat.InRange(unit.Kind, cell, other.Cell))
                {
                    targets.Add(other);
                }
            }

            return targets.AsReadOnly();
        }

        public Forecast Forecast(Unit attacker, Cell from, Unit defender)
        {
            Check(attacker, nameof(attacker));
            Check(defender, nameof(defender));
            return Combat.Forecast(Rules, Board, attacker, from, defender);
        }

        public bool Move(Unit unit, Cell destination, out IReadOnlyList<Cell> path)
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
        public bool CancelMove(Unit unit)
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

        public bool Attack(Unit unit, Unit target)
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

        public bool Wait(Unit unit)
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
            if (!IsRunning || Phase != Phase.Player)
            {
                return false;
            }

            BeginPhase(Phase.Enemy, Turn);
            return true;
        }

        // 敵を 1 体だけ動かす。1 体ずつ呼ばせるのは、表示が 1 体の移動と攻撃を見せ終えてから次を動かせるようにするため。
        // 最後の 1 体が動いたら、この呼び出しの中で次のターンの自軍フェーズを始める。
        public bool StepEnemy()
        {
            if (!IsRunning || Phase != Phase.Enemy)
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
        private void Act(Unit unit, Plan plan)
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

        private Unit NextEnemy()
        {
            foreach (var unit in _units)
            {
                if (unit.Team == Faction.Enemy && !unit.IsDead && !unit.HasActed)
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
                Finish(Outcome.TurnLimit);
                return;
            }

            BeginPhase(Phase.Player, Turn + 1);
        }

        private void AfterPlayerAction()
        {
            if (!IsRunning || !Rules.AutoEndTurn)
            {
                return;
            }

            foreach (var unit in _units)
            {
                if (unit.Team == Faction.Player && !unit.IsDead && !unit.HasActed)
                {
                    return;
                }
            }

            EndPlayerPhase();
        }

        private void BeginPhase(Phase phase, int turn)
        {
            Phase = phase;
            Turn = turn;
            var team = phase == Phase.Player ? Faction.Player : Faction.Enemy;
            foreach (var unit in _units)
            {
                if (unit.Team == team)
                {
                    unit.BeginPhase();
                }
            }

            PhaseStarted?.Invoke(phase, turn);
        }

        private void Place(Unit unit, IReadOnlyList<Cell> route)
        {
            unit.MoveTo(route[route.Count - 1]);
            UnitMoved?.Invoke(unit, route);
        }

        private static bool CanStrike(Unit unit, Unit target)
        {
            return !unit.IsDead
                && !target.IsDead
                && target.Team != unit.Team
                && Combat.InRange(unit.Kind, unit.Cell, target.Cell);
        }

        private void Strike(Unit attacker, Unit defender)
        {
            var forecast = Combat.Forecast(Rules, Board, attacker, attacker.Cell, defender);
            Hit(attacker, defender, forecast.Damage, false);
            if (!IsRunning || defender.IsDead || !forecast.Counters)
            {
                return;
            }

            Hit(defender, attacker, forecast.CounterDamage, true);
        }

        private void Hit(Unit attacker, Unit defender, int damage, bool isCounter)
        {
            defender.Health.TakeDamage(damage);
            UnitAttacked?.Invoke(new Strike(attacker, defender, damage, isCounter));
            if (!defender.IsDead)
            {
                return;
            }

            UnitKilled?.Invoke(defender);
            if (AliveCount(Faction.Enemy) == 0)
            {
                Finish(Outcome.Won);
            }
            else if (AliveCount(Faction.Player) == 0)
            {
                Finish(Outcome.Defeated);
            }
        }

        private void Finish(Outcome outcome)
        {
            Outcome = outcome;
            Phase = Phase.Ended;
            Ended?.Invoke(outcome);
        }

        private bool CanCommand(Unit unit)
        {
            Check(unit, nameof(unit));
            return IsRunning
                && Phase == Phase.Player
                && unit.Team == Faction.Player
                && !unit.IsDead
                && !unit.HasActed;
        }

        private bool Owns(Unit unit)
        {
            return unit != null && unit.Index < _units.Length && ReferenceEquals(_units[unit.Index], unit);
        }

        private void Check(Unit unit, string name)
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

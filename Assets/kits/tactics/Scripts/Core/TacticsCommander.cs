using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Tactics.Core
{
    // 自軍フェーズの操作を、入力機器を見ずに TacticsCommand だけで進める。
    // 規則に合わない操作は TacticsGame と同じく例外にせず false を返して何も変えない。押せる操作を表示の側で先に確かめさせないため。
    // 敵フェーズへの移りと決着は TacticsGame のイベントで知る。自動のターン終了や反撃での全滅は、この型を通らずに起きるため。
    public sealed class TacticsCommander
    {
        private static readonly IReadOnlyList<TacticsCell> _noCells = new ReadOnlyCollection<TacticsCell>(Array.Empty<TacticsCell>());
        private static readonly IReadOnlyList<TacticsUnit> _noUnits = new ReadOnlyCollection<TacticsUnit>(Array.Empty<TacticsUnit>());

        private readonly TacticsGame _game;
        private HashSet<TacticsCell> _rangeCells = new HashSet<TacticsCell>();

        public TacticsCommander(TacticsGame game)
        {
            _game = game ?? throw new ArgumentNullException(nameof(game));
            Mode = TacticsCommanderMode.Browse;
            Cursor = FirstCursor();
            Targets = _noUnits;
            SetRange(Hover(Cursor));
            _game.PhaseStarted += (phase, turn) => Release(Cursor);
            _game.Ended += outcome => Release(Cursor);
        }

        public event Action<TacticsCell> CursorMoved;

        public event Action<TacticsCommanderMode> ModeChanged;

        public event Action<IReadOnlyList<TacticsCell>> RangeChanged;

        public TacticsGame Game => _game;

        public TacticsCell Cursor { get; private set; }

        public TacticsCommanderMode Mode { get; private set; }

        // Browse の間は null。
        public TacticsUnit Selected { get; private set; }

        // ChooseTarget で、今のマスから攻撃できる相手。地図の units の順。
        public IReadOnlyList<TacticsUnit> Targets { get; private set; }

        // Browse では乗せた敵の脅威範囲、ChooseMove では止まれるマス、ChooseTarget では攻撃の届くマス。行ごとに左から並べる。
        public IReadOnlyList<TacticsCell> Range { get; private set; }

        public bool IsAccepting => _game.IsRunning && _game.Phase == TacticsPhase.Player;

        public bool InRange(TacticsCell cell)
        {
            return _rangeCells.Contains(cell);
        }

        public bool Handle(TacticsCommand command)
        {
            if (!IsAccepting)
            {
                return false;
            }

            switch (command.Kind)
            {
                case TacticsCommandKind.Move:
                    return MoveCursor(command.Dx, command.Dy);
                case TacticsCommandKind.Confirm:
                    return Confirm();
                case TacticsCommandKind.Cancel:
                    return Cancel();
                case TacticsCommandKind.EndTurn:
                    return EndTurn();
                default:
                    throw new ArgumentOutOfRangeException(nameof(command), command.Kind, "unknown command");
            }
        }

        private bool MoveCursor(int dx, int dy)
        {
            var board = _game.Board;
            var next = new TacticsCell(Clamp(Cursor.X + dx, board.Width - 1), Clamp(Cursor.Y + dy, board.Height - 1));
            if (next == Cursor)
            {
                return false;
            }

            Transition(Mode, next, Mode == TacticsCommanderMode.Browse ? Hover(next) : Range);
            return true;
        }

        private bool Confirm()
        {
            switch (Mode)
            {
                case TacticsCommanderMode.Browse:
                    return Select();
                case TacticsCommanderMode.ChooseMove:
                    return MoveSelected();
                default:
                    return Act();
            }
        }

        private bool Cancel()
        {
            switch (Mode)
            {
                case TacticsCommanderMode.ChooseMove:
                    Release(Selected.Cell);
                    return true;
                case TacticsCommanderMode.ChooseTarget:
                    if (!_game.CancelMove(Selected))
                    {
                        return false;
                    }

                    EnterChooseMove();
                    return true;
                default:
                    return false;
            }
        }

        // 選んでいる間は断る。動かしただけのユニットを、行動も取り消しもせずに残さないため。
        private bool EndTurn()
        {
            return Mode == TacticsCommanderMode.Browse && _game.EndPlayerPhase();
        }

        private bool Select()
        {
            var unit = _game.UnitAt(Cursor);
            if (unit == null || unit.Team != TacticsTeam.Player || unit.HasActed)
            {
                return false;
            }

            Selected = unit;

            // 動いたが行動していないユニットは、この型を通さずに TacticsGame.Move を呼んだときだけできる。そのまま攻撃か待機を選ばせる。
            if (unit.HasMoved)
            {
                EnterChooseTarget();
            }
            else
            {
                EnterChooseMove();
            }

            return true;
        }

        private bool MoveSelected()
        {
            if (!InRange(Cursor) || !_game.Move(Selected, Cursor, out _))
            {
                return false;
            }

            EnterChooseTarget();
            return true;
        }

        private bool Act()
        {
            var unit = Selected;
            var target = _game.UnitAt(Cursor);
            bool acted;
            if (target != null && IsTarget(target))
            {
                acted = _game.Attack(unit, target);
            }
            else if (Cursor == unit.Cell)
            {
                acted = _game.Wait(unit);
            }
            else
            {
                return false;
            }

            if (!acted)
            {
                return false;
            }

            // 自動のターン終了か決着なら、イベントを受けたときにもう Browse に戻っている。そのときは何も変わらず、イベントも重ねて出ない。
            Release(Cursor);
            return true;
        }

        private void EnterChooseMove()
        {
            Targets = _noUnits;
            Transition(TacticsCommanderMode.ChooseMove, Selected.Cell, _game.Reachable(Selected).Stops);
        }

        private void EnterChooseTarget()
        {
            var unit = Selected;
            Targets = _game.TargetsFrom(unit, unit.Cell);
            var cursor = Targets.Count > 0 ? Targets[0].Cell : unit.Cell;
            var cells = new HashSet<TacticsCell>();
            AddReach(unit.Kind, unit.Cell, cells);
            Transition(TacticsCommanderMode.ChooseTarget, cursor, Sorted(cells));
        }

        private void Release(TacticsCell cursor)
        {
            Selected = null;
            Targets = _noUnits;
            Transition(TacticsCommanderMode.Browse, cursor, Hover(cursor));
        }

        // 状態を全部変えてからイベントを出す。受け手が Cursor・Mode・Range のどれを読んでも、そろった値を見るようにするため。
        private void Transition(TacticsCommanderMode mode, TacticsCell cursor, IReadOnlyList<TacticsCell> range)
        {
            var cursorChanged = cursor != Cursor;
            var modeChanged = mode != Mode;
            var rangeChanged = !SameCells(range, Range);
            Cursor = cursor;
            Mode = mode;
            if (rangeChanged)
            {
                SetRange(range);
            }

            if (cursorChanged)
            {
                CursorMoved?.Invoke(cursor);
            }

            if (modeChanged)
            {
                ModeChanged?.Invoke(mode);
            }

            if (rangeChanged)
            {
                RangeChanged?.Invoke(range);
            }
        }

        private void SetRange(IReadOnlyList<TacticsCell> range)
        {
            Range = range;
            _rangeCells = new HashSet<TacticsCell>(range);
        }

        private IReadOnlyList<TacticsCell> Hover(TacticsCell cell)
        {
            if (!IsAccepting)
            {
                return _noCells;
            }

            var unit = _game.UnitAt(cell);
            return unit != null && unit.Team == TacticsTeam.Enemy ? Threat(unit) : _noCells;
        }

        // 止まれるマスのどれかから攻撃が届くマス。止まれるマスそのものを足さないのは、最小射程のある敵が足元を撃てないため。
        private ReadOnlyCollection<TacticsCell> Threat(TacticsUnit enemy)
        {
            var cells = new HashSet<TacticsCell>();
            foreach (var stop in _game.Reachable(enemy).Stops)
            {
                AddReach(enemy.Kind, stop, cells);
            }

            return Sorted(cells);
        }

        // 調べる幅を盤の中に切るのは、射程に大きな数が書かれても盤の外のマスを数えないため。
        private void AddReach(TacticsUnitSpec kind, TacticsCell from, HashSet<TacticsCell> cells)
        {
            var board = _game.Board;
            var minX = (int)Math.Max(0L, (long)from.X - kind.MaxRange);
            var maxX = (int)Math.Min(board.Width - 1L, (long)from.X + kind.MaxRange);
            var minY = (int)Math.Max(0L, (long)from.Y - kind.MaxRange);
            var maxY = (int)Math.Min(board.Height - 1L, (long)from.Y + kind.MaxRange);
            for (var y = minY; y <= maxY; y++)
            {
                for (var x = minX; x <= maxX; x++)
                {
                    var cell = new TacticsCell(x, y);
                    if (TacticsCombat.InRange(kind, from, cell))
                    {
                        cells.Add(cell);
                    }
                }
            }
        }

        private bool IsTarget(TacticsUnit unit)
        {
            foreach (var target in Targets)
            {
                if (target == unit)
                {
                    return true;
                }
            }

            return false;
        }

        private TacticsCell FirstCursor()
        {
            foreach (var unit in _game.Units)
            {
                if (unit.Team == TacticsTeam.Player && !unit.IsDead)
                {
                    return unit.Cell;
                }
            }

            return new TacticsCell(0, 0);
        }

        private static int Clamp(int value, int max)
        {
            return Math.Max(0, Math.Min(max, value));
        }

        private static ReadOnlyCollection<TacticsCell> Sorted(HashSet<TacticsCell> cells)
        {
            var list = new List<TacticsCell>(cells);
            list.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
            return list.AsReadOnly();
        }

        private static bool SameCells(IReadOnlyList<TacticsCell> a, IReadOnlyList<TacticsCell> b)
        {
            if (a.Count != b.Count)
            {
                return false;
            }

            for (var i = 0; i < a.Count; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }

            return true;
        }
    }
}

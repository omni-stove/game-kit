using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Navigation;

namespace Tactics.Core
{
    // 自軍フェーズの操作を、入力機器を見ずに Command だけで進める。
    // 規則に合わない操作は Game と同じく例外にせず false を返して何も変えない。押せる操作を表示の側で先に確かめさせないため。
    // 敵フェーズへの移りと決着は Game のイベントで知る。自動のターン終了や反撃での全滅は、この型を通らずに起きるため。
    public sealed class Commander
    {
        private static readonly IReadOnlyList<Cell> _noCells = new ReadOnlyCollection<Cell>(Array.Empty<Cell>());
        private static readonly IReadOnlyList<Unit> _noUnits = new ReadOnlyCollection<Unit>(Array.Empty<Unit>());

        private readonly Game _game;
        private HashSet<Cell> _rangeCells = new HashSet<Cell>();

        public Commander(Game game)
        {
            _game = game ?? throw new ArgumentNullException(nameof(game));
            Mode = CommanderMode.Browse;
            Cursor = FirstCursor();
            Targets = _noUnits;
            SetRange(Hover(Cursor));
            _game.PhaseStarted += (phase, turn) => Release(Cursor);
            _game.Ended += outcome => Release(Cursor);
        }

        public event Action<Cell> CursorMoved;

        public event Action<CommanderMode> ModeChanged;

        public event Action<IReadOnlyList<Cell>> RangeChanged;

        public Game Game => _game;

        public Cell Cursor { get; private set; }

        public CommanderMode Mode { get; private set; }

        // Browse の間は null。
        public Unit Selected { get; private set; }

        // ChooseTarget で、今のマスから攻撃できる相手。地図の units の順。
        public IReadOnlyList<Unit> Targets { get; private set; }

        // Browse では乗せた敵の脅威範囲、ChooseMove では止まれるマス、ChooseTarget では攻撃の届くマス。行ごとに左から並べる。
        public IReadOnlyList<Cell> Range { get; private set; }

        public bool IsAccepting => _game.IsRunning && _game.Phase == Phase.Player;

        // 取り消しの操作で戻せるものがあるか。同じキーを別の操作 (ポーズなど) にも割り当てたとき、どちらにするかを先に決められるようにする。
        public bool CanCancel => IsAccepting && Mode != CommanderMode.Browse;

        public bool InRange(Cell cell)
        {
            return _rangeCells.Contains(cell);
        }

        public bool Handle(Command command)
        {
            if (!IsAccepting)
            {
                return false;
            }

            switch (command.Kind)
            {
                case CommandKind.Move:
                    return MoveCursor(command.Dx, command.Dy);
                case CommandKind.Confirm:
                    return Confirm();
                case CommandKind.Cancel:
                    return Cancel();
                case CommandKind.EndTurn:
                    return EndTurn();
                default:
                    throw new ArgumentOutOfRangeException(nameof(command), command.Kind, "unknown command");
            }
        }

        private bool MoveCursor(int dx, int dy)
        {
            var board = _game.Board;
            var next = new Cell(Clamp(Cursor.X + dx, board.Width - 1), Clamp(Cursor.Y + dy, board.Height - 1));
            if (next == Cursor)
            {
                return false;
            }

            Transition(Mode, next, Mode == CommanderMode.Browse ? Hover(next) : Range);
            return true;
        }

        private bool Confirm()
        {
            switch (Mode)
            {
                case CommanderMode.Browse:
                    return Select();
                case CommanderMode.ChooseMove:
                    return MoveSelected();
                default:
                    return Act();
            }
        }

        private bool Cancel()
        {
            switch (Mode)
            {
                case CommanderMode.ChooseMove:
                    Release(Selected.Cell);
                    return true;
                case CommanderMode.ChooseTarget:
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
            return Mode == CommanderMode.Browse && _game.EndPlayerPhase();
        }

        private bool Select()
        {
            var unit = _game.UnitAt(Cursor);
            if (unit == null || unit.Team != Faction.Player || unit.HasActed)
            {
                return false;
            }

            Selected = unit;

            // 動いたが行動していないユニットは、この型を通さずに Game.Move を呼んだときだけできる。そのまま攻撃か待機を選ばせる。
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
            Transition(CommanderMode.ChooseMove, Selected.Cell, _game.Reachable(Selected).Stops);
        }

        private void EnterChooseTarget()
        {
            var unit = Selected;
            Targets = _game.TargetsFrom(unit, unit.Cell);
            var cursor = Targets.Count > 0 ? Targets[0].Cell : unit.Cell;
            var cells = new HashSet<Cell>();
            AddReach(unit.Kind, unit.Cell, cells);
            Transition(CommanderMode.ChooseTarget, cursor, Sorted(cells));
        }

        private void Release(Cell cursor)
        {
            Selected = null;
            Targets = _noUnits;
            Transition(CommanderMode.Browse, cursor, Hover(cursor));
        }

        // 状態を全部変えてからイベントを出す。受け手が Cursor・Mode・Range のどれを読んでも、そろった値を見るようにするため。
        private void Transition(CommanderMode mode, Cell cursor, IReadOnlyList<Cell> range)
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

        private void SetRange(IReadOnlyList<Cell> range)
        {
            Range = range;
            _rangeCells = new HashSet<Cell>(range);
        }

        private IReadOnlyList<Cell> Hover(Cell cell)
        {
            if (!IsAccepting)
            {
                return _noCells;
            }

            var unit = _game.UnitAt(cell);
            return unit != null && unit.Team == Faction.Enemy ? Threat(unit) : _noCells;
        }

        // 止まれるマスのどれかから攻撃が届くマス。止まれるマスそのものを足さないのは、最小射程のある敵が足元を撃てないため。
        private ReadOnlyCollection<Cell> Threat(Unit enemy)
        {
            var cells = new HashSet<Cell>();
            foreach (var stop in _game.Reachable(enemy).Stops)
            {
                AddReach(enemy.Kind, stop, cells);
            }

            return Sorted(cells);
        }

        // 調べる幅を盤の中に切るのは、射程に大きな数が書かれても盤の外のマスを数えないため。
        private void AddReach(UnitSpec kind, Cell from, HashSet<Cell> cells)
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
                    var cell = new Cell(x, y);
                    if (Combat.InRange(kind, from, cell))
                    {
                        cells.Add(cell);
                    }
                }
            }
        }

        private bool IsTarget(Unit unit)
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

        private Cell FirstCursor()
        {
            foreach (var unit in _game.Units)
            {
                if (unit.Team == Faction.Player && !unit.IsDead)
                {
                    return unit.Cell;
                }
            }

            return new Cell(0, 0);
        }

        private static int Clamp(int value, int max)
        {
            return Math.Max(0, Math.Min(max, value));
        }

        private static ReadOnlyCollection<Cell> Sorted(HashSet<Cell> cells)
        {
            var list = new List<Cell>(cells);
            list.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
            return list.AsReadOnly();
        }

        private static bool SameCells(IReadOnlyList<Cell> a, IReadOnlyList<Cell> b)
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

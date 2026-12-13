using System;
using System.Collections.Generic;
using System.Numerics;

namespace GameKit.Core
{
    public sealed class VisionGrid
    {
        private readonly string[] _factionIds;

        // マスごとに最後に見えた回の番号を持ち、BeginSight は番号を進めるだけにして、毎フレーム格子を書き換えずに「今見えている」を「前に見た」へ下げる。
        private readonly int[][] _stamps;
        private readonly int[] _now;

        // 番号がこれ以上のマスを今見えているとする。上限で視界の計算を何回かの更新に分ける間は、_now だけを進めてこれを据え置き、
        // 一巡を見終えるまで前の巡で見えたマスを見えたままにして、途中で霧が欠けないようにする。
        private readonly int[] _shown;

        private bool _passOpen;
        private bool _updating;
        private bool _closesPass;
        private int _passEnd;
        private int _cursor;

        public VisionGrid(CrowdGrid grid, IReadOnlyList<string> factionIds)
        {
            Grid = grid ?? throw new ArgumentNullException(nameof(grid));
            if (factionIds == null)
            {
                throw new ArgumentNullException(nameof(factionIds));
            }

            if (factionIds.Count == 0)
            {
                throw new ArgumentException(nameof(factionIds) + " must name at least one faction", nameof(factionIds));
            }

            _factionIds = new string[factionIds.Count];
            _stamps = new int[factionIds.Count][];
            _now = new int[factionIds.Count];
            _shown = new int[factionIds.Count];
            for (var i = 0; i < factionIds.Count; i++)
            {
                var id = SpecLists.Id(factionIds[i], nameof(factionIds));
                if (Array.IndexOf(_factionIds, id, 0, i) >= 0)
                {
                    throw new ArgumentException(nameof(factionIds) + " names '" + id + "' twice", nameof(factionIds));
                }

                _factionIds[i] = id;
                _stamps[i] = new int[grid.Spec.CellCount];
                _now[i] = 1;
                _shown[i] = 1;
            }
        }

        public CrowdGrid Grid { get; }

        public IReadOnlyList<string> FactionIds => _factionIds;

        public int FactionIndexOf(string factionId)
        {
            return factionId == null ? -1 : Array.IndexOf(_factionIds, factionId.Trim());
        }

        // 1 回の更新で見る側の数。0 なら上限なし。
        public int LooksPerUpdate => Grid.Spec.MaxSightLooksPerUpdate;

        // BeginUpdate で始めた一巡を、まだ見終えていないか。
        public bool SightPassOpen => _passOpen;

        // 陣営の今見えているマスをすぐに前に見たへ下げ、新しく見直す。上限を見ないので、BeginUpdate と EndUpdate で分けて見る間にも呼べる。
        public void BeginSight(int faction)
        {
            RequireFaction(faction);
            Advance(faction);
            _shown[faction] = _now[faction];
        }

        // 1 回の更新の始めに呼び、この更新で Look に渡す見る側の範囲を受け取る。呼ぶ側は見る側に 0 から eyeCount - 1 の番号を振り、
        // firstEye から返した数だけ Look し、終えたら EndUpdate を呼ぶ。一巡を見終えるまで、前の巡で見えたマスは見えたままにする。
        // 一巡の終わりは一巡を始めた更新の eyeCount で決め、後から増えた見る側は次の巡で見る。見る側が増え続けても一巡が必ず終わるようにするため。
        public int BeginUpdate(int eyeCount, out int firstEye)
        {
            SpecGuard.AtLeast(eyeCount, 0, nameof(eyeCount));
            if (_updating)
            {
                throw new InvalidOperationException("call " + nameof(EndUpdate) + " before beginning another update");
            }

            if (!_passOpen)
            {
                for (var i = 0; i < _factionIds.Length; i++)
                {
                    Advance(i);
                }

                _passOpen = true;
                _passEnd = eyeCount;
                _cursor = 0;
            }

            var end = Math.Min(_passEnd, eyeCount);
            firstEye = Math.Min(_cursor, end);
            var count = end - firstEye;
            if (LooksPerUpdate > 0 && count > LooksPerUpdate)
            {
                count = LooksPerUpdate;
            }

            _cursor = firstEye + count;
            _closesPass = _cursor >= end;
            _updating = true;
            return count;
        }

        // 一巡を見終えた更新なら、その巡で見えなかったマスを前に見たへ下げる。
        public void EndUpdate()
        {
            if (!_updating)
            {
                throw new InvalidOperationException("call " + nameof(BeginUpdate) + " before " + nameof(EndUpdate));
            }

            _updating = false;
            if (!_closesPass)
            {
                return;
            }

            for (var i = 0; i < _factionIds.Length; i++)
            {
                _shown[i] = _now[i];
            }

            _passOpen = false;
        }

        public int Look(int faction, Vector3 position)
        {
            return Look(faction, position, Grid.Spec.SightRadius);
        }

        // 中心が半径の内にあり、視線の通るマスを今見えているにする。半径がマスより小さくても立っているマスは必ず見える。
        public int Look(int faction, Vector3 position, float radius)
        {
            RequireFaction(faction);
            SpecGuard.NonNegativeFinite(radius, nameof(radius));
            if (!Grid.TryCellOf(position, out var ownColumn, out var ownRow))
            {
                return 0;
            }

            var spec = Grid.Spec;
            var cell = (double)spec.CellSize;
            var firstColumn = Clamp(Math.Floor((position.X - radius - spec.OriginX) / cell), spec.Columns);
            var lastColumn = Clamp(Math.Floor((position.X + radius - spec.OriginX) / cell), spec.Columns);
            var firstRow = Clamp(Math.Floor((position.Z - radius - spec.OriginZ) / cell), spec.Rows);
            var lastRow = Clamp(Math.Floor((position.Z + radius - spec.OriginZ) / cell), spec.Rows);
            var radiusSquared = (double)radius * radius;
            var stamps = _stamps[faction];
            var now = _now[faction];
            var marked = 0;
            for (var row = firstRow; row <= lastRow; row++)
            {
                var dz = spec.OriginZ + (row + 0.5) * cell - position.Z;
                for (var column = firstColumn; column <= lastColumn; column++)
                {
                    var dx = spec.OriginX + (column + 0.5) * cell - position.X;
                    var own = column == ownColumn && row == ownRow;
                    var index = row * spec.Columns + column;
                    if (stamps[index] == now || (!own && dx * dx + dz * dz > radiusSquared))
                    {
                        continue;
                    }

                    if (own || CanSee(ownColumn, ownRow, column, row))
                    {
                        stamps[index] = now;
                        marked++;
                    }
                }
            }

            return marked;
        }

        public CrowdVisibility VisibilityAt(int faction, int column, int row)
        {
            RequireFaction(faction);
            var stamp = _stamps[faction][Grid.IndexOf(column, row)];
            return stamp == 0 ? CrowdVisibility.Unseen : stamp >= _shown[faction] ? CrowdVisibility.Visible : CrowdVisibility.Seen;
        }

        public CrowdVisibility VisibilityAt(int faction, Vector3 position)
        {
            RequireFaction(faction);
            return Grid.TryCellOf(position, out var column, out var row) ? VisibilityAt(faction, column, row) : CrowdVisibility.Unseen;
        }

        public void Forget(int faction)
        {
            RequireFaction(faction);
            Array.Clear(_stamps[faction], 0, _stamps[faction].Length);
            _now[faction] = 1;
            _shown[faction] = 1;
        }

        // 見る側と見られる側の両方を目の高さに置き、立っているユニットが見えるかで決める。間のマスは視線を切る印か、視線より高い地面で視線を切る。
        public bool CanSee(int fromColumn, int fromRow, int toColumn, int toRow)
        {
            var from = Grid.IndexOf(fromColumn, fromRow);
            var to = Grid.IndexOf(toColumn, toRow);
            var eyeHeight = Grid.Spec.EyeHeight;
            var eye = Grid.HeightAt(from) + eyeHeight;
            var target = Grid.HeightAt(to) + eyeHeight;
            var dc = Math.Abs(toColumn - fromColumn);
            var dr = Math.Abs(toRow - fromRow);
            var sc = Math.Sign(toColumn - fromColumn);
            var sr = Math.Sign(toRow - fromRow);
            var steps = Math.Max(dc, dr);
            var error = dc - dr;
            var column = fromColumn;
            var row = fromRow;
            for (var i = 1; i <= steps; i++)
            {
                var line = eye + (target - eye) * i / steps;
                var twice = error * 2;
                var movesColumn = twice > -dr;
                var movesRow = twice < dc;
                if (movesColumn && movesRow && Blocks(column + sc, row, line) && Blocks(column, row + sr, line))
                {
                    return false;
                }

                if (movesColumn)
                {
                    error -= dr;
                    column += sc;
                }

                if (movesRow)
                {
                    error += dc;
                    row += sr;
                }

                if (column == toColumn && row == toRow)
                {
                    return true;
                }

                if (Blocks(column, row, line))
                {
                    return false;
                }
            }

            return true;
        }

        private bool Blocks(int column, int row, float line)
        {
            var index = row * Grid.Columns + column;
            return Grid.BlocksSightAt(index) || Grid.HeightAt(index) > line;
        }

        private void Advance(int faction)
        {
            if (_now[faction] == int.MaxValue)
            {
                Renumber(faction);
            }

            _now[faction]++;
        }

        // 番号が尽きたら、前に見た・前の巡で見えた・今の巡で見えたの別を保ったまま小さな番号に振り直す。
        // 番号は _now より大きくならず、_now は _shown より高々 1 大きいので、マスの番号はこの 3 つと 0 のどれかになる。
        private void Renumber(int faction)
        {
            var now = _now[faction];
            var shown = _shown[faction];
            var stamps = _stamps[faction];
            for (var i = 0; i < stamps.Length; i++)
            {
                var stamp = stamps[i];
                if (stamp != 0)
                {
                    stamps[i] = stamp < shown ? 1 : stamp == shown ? 2 : 3;
                }
            }

            _shown[faction] = 2;
            _now[faction] = now > shown ? 3 : 2;
        }

        private void RequireFaction(int faction)
        {
            if (faction < 0 || faction >= _factionIds.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(faction), faction, "faction must be an index of " + nameof(FactionIds));
            }
        }

        private static int Clamp(double value, int count)
        {
            return value < 0 ? 0 : value >= count ? count - 1 : (int)value;
        }
    }
}

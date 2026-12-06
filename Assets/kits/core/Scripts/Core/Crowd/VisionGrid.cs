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
            }
        }

        public CrowdGrid Grid { get; }

        public IReadOnlyList<string> FactionIds => _factionIds;

        public int FactionIndexOf(string factionId)
        {
            return factionId == null ? -1 : Array.IndexOf(_factionIds, factionId.Trim());
        }

        public void BeginSight(int faction)
        {
            RequireFaction(faction);
            if (_now[faction] < int.MaxValue)
            {
                _now[faction]++;
                return;
            }

            var stamps = _stamps[faction];
            for (var i = 0; i < stamps.Length; i++)
            {
                if (stamps[i] != 0)
                {
                    stamps[i] = 1;
                }
            }

            _now[faction] = 2;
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
            return stamp == 0 ? CrowdVisibility.Unseen : stamp == _now[faction] ? CrowdVisibility.Visible : CrowdVisibility.Seen;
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

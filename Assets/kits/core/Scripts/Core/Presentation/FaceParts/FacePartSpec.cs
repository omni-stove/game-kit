using System;
using System.Collections.Generic;
using System.Numerics;

namespace GameKit.Core
{
    public sealed class FacePartSpec
    {
        // mirror が true なら、右の角度だけを書けば左は X の符号を反して使う。左右対称の顔で同じキーを 2 度書かせないため。
        public FacePartSpec(
            string id,
            bool mirror = false,
            IReadOnlyList<FaceCurveKey> yaw = null,
            IReadOnlyList<FaceCurveKey> pitch = null,
            IReadOnlyList<FacePartCell> cells = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            Mirror = mirror;
            Yaw = SortedKeys(yaw, mirror ? 0f : -FaceViewAngles.MaxYaw, FaceViewAngles.MaxYaw, nameof(yaw));
            Pitch = SortedKeys(pitch, -FaceViewAngles.MaxPitch, FaceViewAngles.MaxPitch, nameof(pitch));
            Cells = SortedCells(cells, mirror ? 0f : -FaceViewAngles.MaxYaw, nameof(cells));
        }

        public string Id { get; }

        public bool Mirror { get; }

        public IReadOnlyList<FaceCurveKey> Yaw { get; }

        public IReadOnlyList<FaceCurveKey> Pitch { get; }

        public IReadOnlyList<FacePartCell> Cells { get; }

        // キーとコマを引く Yaw。mirror なら左右を畳んだ 0〜180。
        public float SideYaw(float yaw)
        {
            return Mirror ? Math.Abs(yaw) : yaw;
        }

        public Vector2 OffsetAt(FaceViewAngles view)
        {
            var fromYaw = Evaluate(Yaw, SideYaw(view.Yaw));
            if (Mirror && view.Yaw < 0f)
            {
                fromYaw.X = -fromYaw.X;
            }

            return fromYaw + Evaluate(Pitch, view.Pitch);
        }

        // 何番目のコマの欄か。欄が無ければ -1。最初の欄の From より手前は最初の欄とみなす。
        public int CellEntryAt(float sideYaw)
        {
            if (Cells.Count == 0)
            {
                return -1;
            }

            var found = 0;
            for (var i = 1; i < Cells.Count; i++)
            {
                if (sideYaw >= Cells[i].From)
                {
                    found = i;
                }
            }

            return found;
        }

        // 境目のあたりでカメラが揺れてもコマが行き来しないよう、今の欄の幅を両側に hysteresis だけ広げた中なら留まる。
        public bool CellEntryHolds(int entry, float sideYaw, float hysteresis)
        {
            if (entry < 0 || entry >= Cells.Count)
            {
                return false;
            }

            var lower = entry == 0 ? float.NegativeInfinity : Cells[entry].From - hysteresis;
            var upper = entry == Cells.Count - 1 ? float.PositiveInfinity : Cells[entry + 1].From + hysteresis;
            return sideYaw >= lower && sideYaw < upper;
        }

        private static Vector2 Evaluate(IReadOnlyList<FaceCurveKey> keys, float angle)
        {
            if (keys.Count == 0)
            {
                return Vector2.Zero;
            }

            if (angle <= keys[0].Angle)
            {
                return new Vector2(keys[0].X, keys[0].Y);
            }

            for (var i = 1; i < keys.Count; i++)
            {
                var next = keys[i];
                if (angle <= next.Angle)
                {
                    var previous = keys[i - 1];
                    var t = (angle - previous.Angle) / (next.Angle - previous.Angle);
                    return new Vector2(Lerp(previous.X, next.X, t), Lerp(previous.Y, next.Y, t));
                }
            }

            var last = keys[keys.Count - 1];
            return new Vector2(last.X, last.Y);
        }

        private static float Lerp(float a, float b, float t)
        {
            return a + ((b - a) * t);
        }

        private static FaceCurveKey[] SortedKeys(IReadOnlyList<FaceCurveKey> keys, float min, float max, string paramName)
        {
            if (keys == null)
            {
                return Array.Empty<FaceCurveKey>();
            }

            var copy = new FaceCurveKey[keys.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                var key = keys[i] ?? throw new ArgumentException(paramName + " must not contain null", paramName);
                if (key.Angle < min || key.Angle > max)
                {
                    throw new ArgumentOutOfRangeException(paramName, key.Angle, paramName + " angles must be between " + min + " and " + max);
                }

                copy[i] = key;
            }

            Array.Sort(copy, (a, b) => a.Angle.CompareTo(b.Angle));
            for (var i = 1; i < copy.Length; i++)
            {
                if (copy[i].Angle == copy[i - 1].Angle)
                {
                    throw new ArgumentException(paramName + " has the angle " + copy[i].Angle + " twice", paramName);
                }
            }

            return copy;
        }

        private static FacePartCell[] SortedCells(IReadOnlyList<FacePartCell> cells, float min, string paramName)
        {
            if (cells == null)
            {
                return Array.Empty<FacePartCell>();
            }

            var copy = new FacePartCell[cells.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                var cell = cells[i] ?? throw new ArgumentException(paramName + " must not contain null", paramName);
                if (cell.From < min)
                {
                    throw new ArgumentOutOfRangeException(paramName, cell.From, paramName + " must start at " + min + " or later");
                }

                copy[i] = cell;
            }

            Array.Sort(copy, (a, b) => a.From.CompareTo(b.From));
            for (var i = 1; i < copy.Length; i++)
            {
                if (copy[i].From == copy[i - 1].From)
                {
                    throw new ArgumentException(paramName + " starts twice at " + copy[i].From, paramName);
                }
            }

            return copy;
        }
    }
}

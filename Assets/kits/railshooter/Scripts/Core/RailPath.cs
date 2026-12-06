using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Numerics;

namespace RailShooter.Core
{
    // 制御点を通る Catmull-Rom の 3D の線と、点から次の点までの区間ごとの速さ。位置は始まりからの道のり (distance) で引く。
    public sealed class RailPath
    {
        // 区間ごとに折れ線で近づけて道のりを測る細かさ。Catmull-Rom の t は道のりに比例しないので、道のりから t を引く表に使う。
        public const int SamplesPerSegment = 32;

        private const float _minDirection = 1e-6f;

        private readonly Vector3[] _points;
        private readonly float[] _segmentStarts;
        private readonly float[] _table;

        public RailPath(string id, IEnumerable<Vector3> points, IEnumerable<float> speeds)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("id must not be empty", nameof(id));
            }

            if (points == null)
            {
                throw new ArgumentNullException(nameof(points));
            }

            if (speeds == null)
            {
                throw new ArgumentNullException(nameof(speeds));
            }

            Id = id.Trim();
            _points = new List<Vector3>(points).ToArray();
            if (_points.Length < 2)
            {
                throw new ArgumentException("points must have at least 2 points", nameof(points));
            }

            for (var i = 0; i < _points.Length; i++)
            {
                var p = _points[i];
                if (!IsFinite(p.X) || !IsFinite(p.Y) || !IsFinite(p.Z))
                {
                    throw new ArgumentException("points[" + i + "] must be finite", nameof(points));
                }

                if (i > 0 && _points[i - 1] == p)
                {
                    throw new ArgumentException("points[" + i + "] is the same as the point before it, which leaves a segment with no length", nameof(points));
                }
            }

            var speedList = new List<float>(speeds);
            if (speedList.Count != _points.Length - 1)
            {
                throw new ArgumentException(
                    "speeds must have one speed for each segment (" + (_points.Length - 1) + " for " + _points.Length + " points), but has " + speedList.Count,
                    nameof(speeds));
            }

            for (var i = 0; i < speedList.Count; i++)
            {
                if (!(speedList[i] > 0f) || float.IsInfinity(speedList[i]))
                {
                    throw new ArgumentOutOfRangeException(nameof(speeds), speedList[i], "speeds[" + i + "] must be positive and finite");
                }
            }

            Points = new ReadOnlyCollection<Vector3>(_points);
            Speeds = new ReadOnlyCollection<float>(speedList);

            _segmentStarts = new float[SegmentCount + 1];
            _table = new float[(SegmentCount * SamplesPerSegment) + 1];
            var previous = _points[0];
            var total = 0f;
            for (var segment = 0; segment < SegmentCount; segment++)
            {
                _segmentStarts[segment] = total;
                for (var k = 1; k <= SamplesPerSegment; k++)
                {
                    var next = Evaluate(segment, (float)k / SamplesPerSegment);
                    total += Vector3.Distance(previous, next);
                    _table[(segment * SamplesPerSegment) + k] = total;
                    previous = next;
                }
            }

            _segmentStarts[SegmentCount] = total;
            Length = total;
        }

        public string Id { get; }

        public IReadOnlyList<Vector3> Points { get; }

        public IReadOnlyList<float> Speeds { get; }

        public int SegmentCount => _points.Length - 1;

        public float Length { get; }

        // 道筋を区間ごとの速さで通して終わりに着くまでの秒数。
        public float Duration
        {
            get
            {
                var seconds = 0f;
                for (var i = 0; i < SegmentCount; i++)
                {
                    seconds += SegmentLength(i) / Speeds[i];
                }

                return seconds;
            }
        }

        public float SegmentStart(int segment)
        {
            CheckSegment(segment);
            return _segmentStarts[segment];
        }

        // 次の区間の始まりと同じ値を返す。始まりに長さを足すと丸めで境目の手前に止まり、次の区間へ移れなくなるため。
        public float SegmentEnd(int segment)
        {
            CheckSegment(segment);
            return _segmentStarts[segment + 1];
        }

        public float SegmentLength(int segment)
        {
            CheckSegment(segment);
            return _segmentStarts[segment + 1] - _segmentStarts[segment];
        }

        // 区間の境目ちょうどの道のりは、後ろの区間に入れる。終わりの道のりは最後の区間とする。
        public int SegmentAt(float distance)
        {
            var d = Clamp(distance);
            var segment = Array.BinarySearch(_segmentStarts, d);
            if (segment < 0)
            {
                segment = ~segment - 1;
            }

            return Math.Min(Math.Max(segment, 0), SegmentCount - 1);
        }

        public float SpeedAt(float distance)
        {
            return Speeds[SegmentAt(distance)];
        }

        public Vector3 PositionAt(float distance)
        {
            var (segment, t) = Locate(distance);
            return Evaluate(segment, t);
        }

        public RailPose PoseAt(float distance)
        {
            var (segment, t) = Locate(distance);
            var tangent = Tangent(segment, t);
            var forward = tangent.LengthSquared() > _minDirection * _minDirection
                ? Vector3.Normalize(tangent)
                : Vector3.Normalize(_points[segment + 1] - _points[segment]);

            var right = Vector3.Cross(Vector3.UnitY, forward);
            if (right.LengthSquared() < _minDirection)
            {
                // 真上か真下へ向かうと上の向きを決める基準が無くなるので、そこでは奥 (+z) を基準にする。
                right = Vector3.Cross(forward, Vector3.UnitZ);
            }

            right = Vector3.Normalize(right);
            var up = Vector3.Normalize(Vector3.Cross(forward, right));
            return new RailPose(Evaluate(segment, t), forward, up, right);
        }

        private (int Segment, float T) Locate(float distance)
        {
            var d = Clamp(distance);
            var index = Array.BinarySearch(_table, d);
            if (index >= 0)
            {
                return FromSample(Math.Min(index, _table.Length - 1), 0f);
            }

            var upper = ~index;
            if (upper >= _table.Length)
            {
                return (SegmentCount - 1, 1f);
            }

            var lower = upper - 1;
            var span = _table[upper] - _table[lower];
            var fraction = span > 0f ? (d - _table[lower]) / span : 0f;
            return FromSample(lower, fraction);
        }

        private (int Segment, float T) FromSample(int sample, float fraction)
        {
            if (sample >= _table.Length - 1)
            {
                return (SegmentCount - 1, 1f);
            }

            var segment = sample / SamplesPerSegment;
            var t = ((sample % SamplesPerSegment) + fraction) / SamplesPerSegment;
            return (segment, t);
        }

        private Vector3 Evaluate(int segment, float t)
        {
            var (p0, p1, p2, p3) = Controls(segment);
            var t2 = t * t;
            var t3 = t2 * t;
            return 0.5f * ((2f * p1) + ((p2 - p0) * t) + (((2f * p0) - (5f * p1) + (4f * p2) - p3) * t2) + (((3f * p1) - p0 - (3f * p2) + p3) * t3));
        }

        private Vector3 Tangent(int segment, float t)
        {
            var (p0, p1, p2, p3) = Controls(segment);
            var t2 = t * t;
            return 0.5f * ((p2 - p0) + (2f * ((2f * p0) - (5f * p1) + (4f * p2) - p3) * t) + (3f * ((3f * p1) - p0 - (3f * p2) + p3) * t2));
        }

        // 端の外の制御点は、端の点を挟んで隣の点を折り返した所に置く。端の点を重ねると、そこで速さが 0 になり向きが定まらないため。
        private (Vector3, Vector3, Vector3, Vector3) Controls(int segment)
        {
            var last = _points.Length - 1;
            var p1 = _points[segment];
            var p2 = _points[segment + 1];
            var p0 = segment > 0 ? _points[segment - 1] : (2f * p1) - p2;
            var p3 = segment + 2 <= last ? _points[segment + 2] : (2f * p2) - p1;
            return (p0, p1, p2, p3);
        }

        private float Clamp(float distance)
        {
            if (float.IsNaN(distance))
            {
                throw new ArgumentException("distance must be a number", nameof(distance));
            }

            return Math.Min(Math.Max(distance, 0f), Length);
        }

        private void CheckSegment(int segment)
        {
            if (segment < 0 || segment >= SegmentCount)
            {
                throw new ArgumentOutOfRangeException(nameof(segment), segment, "segment must be between 0 and " + (SegmentCount - 1));
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}

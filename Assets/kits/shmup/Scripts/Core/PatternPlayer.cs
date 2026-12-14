using System;
using System.Numerics;

namespace Shmup.Core
{
    // 1 つの弾幕を、弾の配列と同じ固定の刻みで撃ち進める。撃つ時刻は刻みの数から求め、足し続けた時刻の誤差で撃つ刻みがずれないようにする。
    public sealed class PatternPlayer
    {
        private const double _tolerance = 1e-6;
        private const float _radiansToDegrees = 180f / MathF.PI;

        private readonly PatternPlayer[] _children;
        private int _steps;
        private int _startedChildren;

        public PatternPlayer(PatternCatalog catalog, string patternId)
            : this((catalog ?? throw new ArgumentNullException(nameof(catalog))).Find(patternId), catalog)
        {
        }

        private PatternPlayer(Pattern pattern, PatternCatalog catalog)
        {
            Pattern = pattern;
            _children = new PatternPlayer[pattern.Steps.Count];
            for (var i = 0; i < _children.Length; i++)
            {
                _children[i] = new PatternPlayer(catalog.Find(pattern.Steps[i].PatternId), catalog);
            }
        }

        public Pattern Pattern { get; }

        // 撃ち終えた斉射の数。合成では段の弾幕が撃った数を数えず 0 のまま。
        public int Volleys { get; private set; }

        public bool Finished
        {
            get
            {
                if (Pattern.Kind != PatternKind.Sequence)
                {
                    return Volleys == Pattern.Repeat;
                }

                if (_startedChildren < _children.Length)
                {
                    return false;
                }

                foreach (var child in _children)
                {
                    if (!child.Finished)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public void Restart()
        {
            _steps = 0;
            _startedChildren = 0;
            Volleys = 0;
            foreach (var child in _children)
            {
                child.Restart();
            }
        }

        // 刻みの頭の時刻に来た斉射を origin から撃ち、撃てた弾の数を返す。自機狙いは、この刻みの target に向けて撃つ。
        public int Step(Vector2 origin, Vector2 target, BulletPool pool)
        {
            if (pool == null)
            {
                throw new ArgumentNullException(nameof(pool));
            }

            var now = (_steps * (double)pool.StepSeconds) + _tolerance;
            _steps++;

            var fired = 0;
            if (Pattern.Kind == PatternKind.Sequence)
            {
                while (_startedChildren < _children.Length && Pattern.Steps[_startedChildren].Delay <= now)
                {
                    _startedChildren++;
                }

                for (var i = 0; i < _startedChildren; i++)
                {
                    if (!_children[i].Finished)
                    {
                        fired += _children[i].Step(origin, target, pool);
                    }
                }

                return fired;
            }

            while (Volleys < Pattern.Repeat && Volleys * (double)Pattern.Interval <= now)
            {
                fired += Fire(Volleys, origin, target, pool);
                Volleys++;
            }

            return fired;
        }

        private int Fire(int volley, Vector2 origin, Vector2 target, BulletPool pool)
        {
            var count = Pattern.Count;
            float first;
            float gap;
            switch (Pattern.Kind)
            {
                case PatternKind.Ring:
                    first = Pattern.Angle;
                    gap = 360f / count;
                    break;
                case PatternKind.Spiral:
                    first = Pattern.Angle + (volley * Pattern.Spin);
                    gap = 360f / count;
                    break;
                case PatternKind.Aimed:
                    Spread(AimDegrees(origin, target), out first, out gap);
                    break;
                default:
                    Spread(Pattern.Angle, out first, out gap);
                    break;
            }

            var fired = 0;
            for (var i = 0; i < count; i++)
            {
                if (pool.Spawn(origin, first + (i * gap), Pattern.Speed, Pattern.Acceleration, Pattern.AngularVelocity, Pattern.Radius, Pattern.VisualId))
                {
                    fired++;
                }
            }

            return fired;
        }

        private void Spread(float center, out float first, out float gap)
        {
            if (Pattern.Count == 1)
            {
                first = center;
                gap = 0f;
                return;
            }

            first = center - (Pattern.Spread / 2f);

            // 一周なら両端が同じ向きに重なるため、core の ShotEmitter と同じく count 等分にする。
            gap = Pattern.Spread >= 360f
                ? 360f / Pattern.Count
                : Pattern.Spread / (Pattern.Count - 1);
        }

        // 自機と撃つ位置が重なって向きが決まらないときは、angle の向きに撃つ。
        private float AimDegrees(Vector2 origin, Vector2 target)
        {
            var dx = target.X - origin.X;
            var dy = target.Y - origin.Y;
            if (dx == 0f && dy == 0f)
            {
                return Pattern.Angle;
            }

            return MathF.Atan2(dy, dx) * _radiansToDegrees;
        }
    }
}

using System;
using System.Numerics;

namespace Shmup.Core
{
    // 弾を項目ごとの配列で持ち、生きている弾を先頭に詰めて使い回す。数千発を毎フレーム回しても、弾ごとのオブジェクトを作らず GC を起こさないため。
    // 弾の番号は消えた弾の穴を末尾の弾で埋めるので、Step・Collide・Clear をまたいで同じ弾を指し続けない。
    public sealed class BulletPool
    {
        public const float DefaultStepSeconds = 1f / Spec.DefaultStepsPerSecond;

        private const float _degreesToRadians = MathF.PI / 180f;

        private readonly float[] _x;
        private readonly float[] _y;
        private readonly float[] _speed;
        private readonly float[] _heading;
        private readonly float[] _acceleration;
        private readonly float[] _angularVelocity;
        private readonly float[] _radius;
        private readonly string[] _visualId;
        private readonly bool[] _grazed;

        public BulletPool(int capacity, PlayArea area, float stepSeconds = DefaultStepSeconds)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "capacity must be at least 1");
            }

            if (!(stepSeconds > 0f) || float.IsInfinity(stepSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(stepSeconds), stepSeconds, "stepSeconds must be positive and finite");
            }

            Capacity = capacity;
            Area = area;
            StepSeconds = stepSeconds;
            _x = new float[capacity];
            _y = new float[capacity];
            _speed = new float[capacity];
            _heading = new float[capacity];
            _acceleration = new float[capacity];
            _angularVelocity = new float[capacity];
            _radius = new float[capacity];
            _visualId = new string[capacity];
            _grazed = new bool[capacity];
        }

        public int Capacity { get; }

        public PlayArea Area { get; }

        public float StepSeconds { get; }

        public int Count { get; private set; }

        // 満杯で撃てなかった弾の数。容量の見積もりが足りないことを、弾が黙って欠けるのではなく数で見せるため。
        public int Dropped { get; private set; }

        public bool Spawn(Vector2 position, float headingDegrees, float speed, float acceleration, float angularVelocity, float radius, string visualId)
        {
            if (Count == Capacity)
            {
                Dropped++;
                return false;
            }

            var i = Count;
            _x[i] = position.X;
            _y[i] = position.Y;
            _heading[i] = headingDegrees * _degreesToRadians;
            _speed[i] = speed;
            _acceleration[i] = acceleration;
            _angularVelocity[i] = angularVelocity * _degreesToRadians;
            _radius[i] = radius;
            _visualId[i] = visualId ?? string.Empty;
            _grazed[i] = false;
            Count++;
            return true;
        }

        public Vector2 PositionOf(int index)
        {
            Check(index);
            return new Vector2(_x[index], _y[index]);
        }

        public float SpeedOf(int index)
        {
            Check(index);
            return _speed[index];
        }

        // 0 以上 360 未満の度で返す。角速度で回り続けた弾の向きを、比べやすい形にそろえるため。
        public float HeadingDegreesOf(int index)
        {
            Check(index);
            var degrees = _heading[index] / _degreesToRadians % 360f;
            return degrees < 0f ? degrees + 360f : degrees;
        }

        public float RadiusOf(int index)
        {
            Check(index);
            return _radius[index];
        }

        public string VisualIdOf(int index)
        {
            Check(index);
            return _visualId[index];
        }

        public bool GrazedOf(int index)
        {
            Check(index);
            return _grazed[index];
        }

        // 固定の刻みで 1 回進める。向きと速さを先に変え、変えた後の速度で位置を進める。
        public void Step()
        {
            var dt = StepSeconds;
            var area = Area;

            // 後ろから回すのは、消した穴を埋める末尾の弾がもう進め終わっていて、2 度進めずに済むため。
            for (var i = Count - 1; i >= 0; i--)
            {
                var heading = _heading[i] + (_angularVelocity[i] * dt);
                var speed = _speed[i] + (_acceleration[i] * dt);
                _heading[i] = heading;
                _speed[i] = speed;
                _x[i] += MathF.Cos(heading) * speed * dt;
                _y[i] += MathF.Sin(heading) * speed * dt;

                if (!area.Holds(_x[i], _y[i], _radius[i]))
                {
                    RemoveAt(i);
                }
            }
        }

        // 円と円で判定する。自機の当たりの円に入った弾は消して数え、当たらずにかすりの円に入った弾は、一発につき最初の 1 度だけ数える。
        public Contact Collide(Vector2 center, float hitRadius, float grazeRadius)
        {
            if (!(hitRadius >= 0f) || float.IsInfinity(hitRadius))
            {
                throw new ArgumentOutOfRangeException(nameof(hitRadius), hitRadius, "hitRadius must be a non-negative finite number");
            }

            if (!(grazeRadius >= hitRadius) || float.IsInfinity(grazeRadius))
            {
                throw new ArgumentOutOfRangeException(nameof(grazeRadius), grazeRadius, "grazeRadius must be finite and at least hitRadius");
            }

            var hits = 0;
            var grazes = 0;
            for (var i = Count - 1; i >= 0; i--)
            {
                var dx = _x[i] - center.X;
                var dy = _y[i] - center.Y;
                var distanceSquared = (dx * dx) + (dy * dy);
                var hitReach = _radius[i] + hitRadius;
                if (distanceSquared < hitReach * hitReach)
                {
                    hits++;
                    RemoveAt(i);
                    continue;
                }

                if (_grazed[i])
                {
                    continue;
                }

                var grazeReach = _radius[i] + grazeRadius;
                if (distanceSquared < grazeReach * grazeReach)
                {
                    _grazed[i] = true;
                    grazes++;
                }
            }

            return new Contact(hits, grazes);
        }

        public void Clear()
        {
            Array.Clear(_visualId, 0, Count);
            Count = 0;
        }

        private void RemoveAt(int index)
        {
            var last = Count - 1;
            _x[index] = _x[last];
            _y[index] = _y[last];
            _speed[index] = _speed[last];
            _heading[index] = _heading[last];
            _acceleration[index] = _acceleration[last];
            _angularVelocity[index] = _angularVelocity[last];
            _radius[index] = _radius[last];
            _visualId[index] = _visualId[last];
            _grazed[index] = _grazed[last];
            _visualId[last] = null;
            Count = last;
        }

        private void Check(int index)
        {
            if (index < 0 || index >= Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "index must be below Count");
            }
        }
    }
}

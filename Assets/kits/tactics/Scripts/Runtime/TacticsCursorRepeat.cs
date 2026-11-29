using System;
using GameKit.Core;
using Tactics.Core;
using UnityEngine;

namespace Tactics.Runtime
{
    // 倒した向きを 1 マスずつの TacticsCommand.Move に変える。倒した瞬間に 1 マス、倒し続けると遅れの後に間隔ごとに 1 マス進める。
    // 機器を読まずに向きと経過秒だけを受けるのは、キーボードとパッドとテストのどれからでも同じ速さで進めるため。
    public sealed class TacticsCursorRepeat
    {
        private int _dx;
        private int _dy;
        private float _untilNext;

        public TacticsCursorRepeat(TacticsRulesSpec rules)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            DelaySeconds = rules.CursorRepeatDelaySeconds;
            IntervalSeconds = rules.CursorRepeatIntervalSeconds;
        }

        public float DelaySeconds { get; }

        public float IntervalSeconds { get; }

        public bool IsHeld => _dx != 0 || _dy != 0;

        // tilt は上と右が正。盤の 0 行目は奥 (画面の上) に並ぶので、上に倒したら行の番号を減らす。
        public TacticsCommand? Step(Vector2 tilt, float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));

            Snap(tilt, out var dx, out var dy);
            if (dx == 0 && dy == 0)
            {
                Reset();
                return null;
            }

            if (dx != _dx || dy != _dy)
            {
                _dx = dx;
                _dy = dy;
                _untilNext = DelaySeconds;
                return TacticsCommand.Move(dx, dy);
            }

            _untilNext -= deltaSeconds;
            if (_untilNext > 0f)
            {
                return null;
            }

            _untilNext += IntervalSeconds;

            // 長いフレームで間隔を何回も越えても 1 マスだけ進め、越えた分は捨てる。持ち越すと続くフレームで溜まった分が毎フレーム出て、カーソルが飛ぶため。
            if (_untilNext <= 0f)
            {
                _untilNext = IntervalSeconds;
            }

            return TacticsCommand.Move(_dx, _dy);
        }

        public void Reset()
        {
            _dx = 0;
            _dy = 0;
            _untilNext = 0f;
        }

        // 斜めを斜めのまま通さないのは、マス目の上で斜めの 1 歩はマンハッタン距離で 2 マスになり、移動範囲の見え方と合わなくなるため。
        // 同じ強さなら横に寄せる。キーの 2DVector は斜めを両軸同じ値にするので、どちらかに決めないと向きが定まらない。
        // 小さな傾きを断る閾値を持たないのは、パッドのスティックには Input System の stickDeadzone が既に掛かっているため。
        private static void Snap(Vector2 tilt, out int dx, out int dy)
        {
            dx = 0;
            dy = 0;
            if (float.IsNaN(tilt.x) || float.IsNaN(tilt.y))
            {
                return;
            }

            var ax = Mathf.Abs(tilt.x);
            var ay = Mathf.Abs(tilt.y);
            if (ax == 0f && ay == 0f)
            {
                return;
            }

            if (ax >= ay)
            {
                dx = tilt.x > 0f ? 1 : -1;
            }
            else
            {
                dy = tilt.y > 0f ? -1 : 1;
            }
        }
    }
}

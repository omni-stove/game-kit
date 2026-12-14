using System;
using GameKit.Core;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;

namespace Rhythm.Runtime
{
    // 入力の出来事の時刻 (Input System の時計) を dspTime に直す。
    // 出来事が届いてから読むまでのフレームの遅れを判定に入れないよう、今の 2 つの時計の差から出来事の古さを引く。
    public sealed class InputClock
    {
        private readonly Func<double> _inputNow;
        private readonly Func<double> _dspNow;

        // 時計を渡せるのは、テストで機器と音を使わずに時刻を決めるため。null なら InputState.currentTime と AudioSettings.dspTime を読む。
        public InputClock(Func<double> inputNow = null, Func<double> dspNow = null)
        {
            _inputNow = inputNow ?? (() => InputState.currentTime);
            _dspNow = dspNow ?? (() => AudioSettings.dspTime);
        }

        public double DspNow()
        {
            return Finite(_dspNow(), "DSP");
        }

        public double ToDsp(double inputTime)
        {
            SpecGuard.Finite(inputTime, nameof(inputTime));
            var inputNow = Finite(_inputNow(), "input");

            // 出来事が今より新しいことは無いはずだが、時計の丸めで僅かに先になったときに未来の時刻を渡さないよう 0 で止める。
            var age = Math.Max(0.0, inputNow - inputTime);
            return DspNow() - age;
        }

        private static double Finite(double value, string clock)
        {
            if (!SpecGuard.IsFinite(value))
            {
                throw new InvalidOperationException("the " + clock + " time is not a finite number: " + JsonWriter.DoubleText(value));
            }

            return value;
        }
    }
}

using System;
using GameKit.Core;

namespace Shooter.Core
{
    public sealed class SpinUpTrigger : ITriggerModel
    {
        private readonly ITriggerModel _inner;
        private readonly float _fullSpinSeconds;
        private float _spinSeconds;

        // 割合で持ち越すと内側の AutoTrigger や Weapon の待ちと浮動小数の丸めが食い違い、早めた弾が弾かれるため、秒数で持つ。
        private float _untilNextShot;
        private readonly bool _firesWhileHeld;
        private bool _held;
        private bool _preSpin;
        private bool _pending;
        private bool _graceTick;
        private readonly bool _holdsInner;
        private bool _innerPressed;

        // 撃つ速さを回転の速さに比例させると、撃ち始めの回転 (1 / 倍率) に SpinUpSeconds かかると決めるだけで
        // 満回転までの時間も決まり、間隔の縮み方を別の値で持たずに済む。
        public SpinUpTrigger(SpinUpSpec spinUp, ITriggerModel inner, bool firesWhileHeld = true)
        {
            Spec = spinUp ?? throw new ArgumentNullException(nameof(spinUp));
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _firesWhileHeld = firesWhileHeld;
            _holdsInner = inner is BeamState;
            _fullSpinSeconds = spinUp.SpinUpSeconds * spinUp.StartIntervalMultiplier;
        }

        public SpinUpSpec Spec { get; }

        public float MinShotSpacingSeconds => _inner.MinShotSpacingSeconds;

        public bool BlocksAds => _inner.BlocksAds;

        public float ChargeFraction => _inner.ChargeFraction;

        public float SpinFraction => _spinSeconds / _fullSpinSeconds;

        public void SetPreSpin(bool spinning)
        {
            _preSpin = spinning;
            _inner.SetPreSpin(spinning);
        }

        public int Press()
        {
            _held = true;
            _graceTick = false;
            _pending = !_firesWhileHeld;
            return TryShootPending();
        }

        // Semi の敵・タレットは離してすぐ押し直すため、離した直後の 1 回の Tick は回転を落とさず、押し直しで回転が戻らなくなるのを防ぐ。
        public int Release()
        {
            _held = false;
            _graceTick = !_firesWhileHeld;
            ReleaseHeldInner();
            return 0;
        }

        public int Tick(float deltaSeconds)
        {
            var shots = _inner.Tick(SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds)));
            var wasSpunUp = SpunUp;
            var spinning = _held || _graceTick;
            _graceTick = false;
            if (spinning || _preSpin)
            {
                _spinSeconds = Math.Min(_fullSpinSeconds, _spinSeconds + deltaSeconds);
            }
            else
            {
                var drop = Spec.SpinDownSeconds > 0f ? deltaSeconds * _fullSpinSeconds / Spec.SpinDownSeconds : _fullSpinSeconds;
                _spinSeconds = Math.Max(0f, _spinSeconds - drop);
            }

            if (!SpunUp)
            {
                ReleaseHeldInner();

                // 回り始めた瞬間に 1 発目を撃つため、撃てる回転に届くまでは次の弾を撃てる状態にしておく。
                _untilNextShot = 0f;
            }
            else if (wasSpunUp)
            {
                // 撃てる回転に届いた Tick は待ちを減らさない。届いたのは Tick の途中で、その後の時間を 1 発目の前に使うと 2 発目が早まる。
                _untilNextShot -= deltaSeconds * SpinFraction;
            }

            if (_firesWhileHeld)
            {
                shots += _held ? TryShoot() : 0;
            }
            else
            {
                // Semi は押すたびに 1 発なので、回り切る前に押した分は回り切った Tick で撃ち、押していなければ持ち越さない。
                shots += TryShootPending();
                if (!spinning)
                {
                    _pending = false;
                }
            }

            // 撃たなかった間の時間を溜めると、撃ち始めに間隔より速く続けて撃ててしまう。
            _untilNextShot = Math.Max(0f, _untilNextShot);
            return shots;
        }

        private int TryShootPending()
        {
            if (!_pending)
            {
                return _firesWhileHeld ? TryShoot() : 0;
            }

            var shots = TryShoot();
            if (shots > 0)
            {
                _pending = false;
            }

            return shots;
        }

        // ビームは押しっぱなしの間だけ照射を数え、押して離すと間隔がフレームの長さに丸まって照射の回数が減るため、回転が足りない間や離した時だけ離す。
        private void ReleaseHeldInner()
        {
            if (_innerPressed)
            {
                _innerPressed = false;
                _inner.Release();
            }
        }

        private bool SpunUp => _spinSeconds >= Spec.SpinUpSeconds;

        private int TryShoot()
        {
            var shots = 0;
            while (SpunUp && _untilNextShot <= 0f)
            {
                var fired = PressInner();
                if (fired <= 0)
                {
                    break;
                }

                shots += fired;
                var interval = MinShotSpacingSeconds;

                // 間隔 0 では 1 回で撃てる回数が決まらず、Semi は押すたびに 1 発なので、どちらも 1 発に留めて余りも持ち越さない。
                if (interval <= 0f || !_firesWhileHeld)
                {
                    _untilNextShot = Math.Max(0f, interval);
                    break;
                }

                // 間隔いっぱいに戻すと、フレームの長さが間隔で割り切れない分だけ毎発遅れ、フレームレートが低いほど連射が遅くなる。
                var late = -_untilNextShot;
                _untilNextShot += interval;

                // 内側も撃つはずだった時刻から数え直させる。撃った Tick から数えると、持ち越して早めた次の弾を内側の待ちが弾く。
                if (late > 0f)
                {
                    shots += _inner.Tick(late);
                }
            }

            return shots;
        }

        // 内側の撃ち方は押してすぐ離し、押しっぱなしで撃たせない。間隔を縮めながら撃つのはこちらが決めるため。
        private int PressInner()
        {
            if (_holdsInner)
            {
                if (_innerPressed)
                {
                    return 0;
                }

                _innerPressed = true;
                return _inner.Press();
            }

            var shots = _inner.Press();
            return shots + _inner.Release();
        }

        public void Cancel()
        {
            _inner.Cancel();
        }

        public void Stow()
        {
            _held = false;
            _preSpin = false;
            _pending = false;
            _graceTick = false;
            _spinSeconds = 0f;
            ReleaseHeldInner();
            _inner.Stow();
        }
    }
}

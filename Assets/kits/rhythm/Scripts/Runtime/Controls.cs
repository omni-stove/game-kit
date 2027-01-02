using System;
using System.Collections.Generic;
using GameKit.Runtime;
using Rhythm.Core;
using UnityEngine.InputSystem;

namespace Rhythm.Runtime
{
    // map を探す・確かめる・有効にする・片付けるは KitControls に任せ、ここはレーンの押す・離すを dspTime の出来事にして溜めるだけを持つ。
    // フレームごとに押されているかを見るのでなく出来事の時刻を使うのは、フレームの長さ (60fps で約 17ms) が判定の幅に乗らないようにするため。
    public sealed class Controls : IDisposable
    {
        private readonly KitControls _controls;
        private readonly InputClock _clock;
        private readonly InputAction[] _lanes;
        private readonly Action<InputAction.CallbackContext>[] _onPressed;
        private readonly Action<InputAction.CallbackContext>[] _onReleased;
        private readonly bool[] _releaseMissed;
        private readonly Queue<LaneInput> _queue = new Queue<LaneInput>();

        // actions はこれが持ち、Dispose で消す。
        public Controls(InputActionAsset actions, int laneCount, InputClock clock = null)
            : this(new KitControls(actions, InputActions.MapName, InputActions.Lanes(laneCount)), clock)
        {
        }

        private Controls(KitControls controls, InputClock clock)
        {
            _controls = controls;
            _clock = clock ?? new InputClock();
            var count = controls.ActionNames.Count;
            _lanes = new InputAction[count];
            _onPressed = new Action<InputAction.CallbackContext>[count];
            _onReleased = new Action<InputAction.CallbackContext>[count];
            _releaseMissed = new bool[count];
            for (var lane = 0; lane < count; lane++)
            {
                var index = lane;
                _lanes[lane] = controls[InputActions.Lane(lane)];
                _onPressed[lane] = context => Push(index, true, context.time);
                _onReleased[lane] = context => OnReleased(index, context);
                _lanes[lane].performed += _onPressed[lane];
                _lanes[lane].canceled += _onReleased[lane];
            }
        }

        // 押した・離したを Feed で Game に渡すたびに呼ぶ。叩いた音をここで鳴らせば、判定の結果を待たずに鳴る。
        public event Action<LaneInput> Fed;

        public InputActionAsset Actions => _controls.Actions;

        public InputClock Clock => _clock;

        public int LaneCount => _lanes.Length;

        // input.json に Pause が無ければ null。レーンだけの前の版の JSON でも遊べるよう、無くても断らない。
        public InputAction Pause => _controls.Map.FindAction(InputActions.Pause, false);

        public bool IsEnabled => _controls.IsEnabled;

        public int Pending => _queue.Count;

        // 読めない JSON は FormatException、map やレーンの操作が足りなければ ArgumentException。
        public static Controls Load(string json, int laneCount, InputClock clock = null)
        {
            return new Controls(KitControls.Load(json, InputActions.MapName, InputActions.Lanes(laneCount)), clock);
        }

        public InputAction Lane(int lane)
        {
            RequireLane(lane);
            return _lanes[lane];
        }

        public void Enable()
        {
            _controls.Enable();
        }

        // 切ると押していたレーンの canceled が届き、離したとして溜まる。
        public void Disable()
        {
            _controls.Disable();
        }

        // 出来事を Input System の時計の時刻で足す。画面のボタンなど、map の外から叩きを入れるときにも使う。
        public void Push(int lane, bool isPress, double inputTime)
        {
            RequireLane(lane);
            _queue.Enqueue(new LaneInput(lane, isPress, _clock.ToDsp(inputTime)));
        }

        public bool TryRead(out LaneInput input)
        {
            CatchMissedReleases();
            if (_queue.Count > 0)
            {
                input = _queue.Dequeue();
                return true;
            }

            input = default;
            return false;
        }

        public void Clear()
        {
            _queue.Clear();
        }

        // 溜まった出来事を古い順に Game に渡す。曲が鳴っていないとき (一時停止中など) の出来事は、戻した後に古い時刻で判定しないよう捨てる。
        // clock は Controls の Clock と同じ dspTime を読む時計にする。
        public int Feed(Game game, SongClock clock)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }

            var fed = 0;
            var dspNow = _clock.DspNow();
            while (TryRead(out var input))
            {
                if (clock.State != SongClockState.Playing || input.Lane >= game.Spec.LaneCount)
                {
                    continue;
                }

                var beat = SongBeats.BeatAt(clock, input.DspTime, dspNow);
                if (input.IsPress)
                {
                    game.Press(input.Lane, beat);
                }
                else
                {
                    game.Release(input.Lane, beat);
                }

                fed++;
                Fed?.Invoke(input);
            }

            return fed;
        }

        public void Dispose()
        {
            if (_controls.IsDisposed)
            {
                return;
            }

            for (var lane = 0; lane < _lanes.Length; lane++)
            {
                _lanes[lane].performed -= _onPressed[lane];
                _lanes[lane].canceled -= _onReleased[lane];
            }

            _controls.Dispose();
            _queue.Clear();
        }

        // macOS で Shift を押すと押しっぱなしのボタンも canceled になる (HeldInput を参照)。ボタンがまだ押されていればその canceled は捨て、
        // 本当に離したときには canceled が届かないので、CatchMissedReleases で押されていないのを見つけた時刻を離した時刻にする。
        private void OnReleased(int lane, InputAction.CallbackContext context)
        {
            if (HeldInput.IsHeld(_lanes[lane]))
            {
                _releaseMissed[lane] = true;
                return;
            }

            _releaseMissed[lane] = false;
            Push(lane, false, context.time);
        }

        private void CatchMissedReleases()
        {
            for (var lane = 0; lane < _releaseMissed.Length; lane++)
            {
                if (_releaseMissed[lane] && !HeldInput.IsHeld(_lanes[lane]))
                {
                    _releaseMissed[lane] = false;
                    _queue.Enqueue(new LaneInput(lane, false, _clock.DspNow()));
                }
            }
        }

        private void RequireLane(int lane)
        {
            if (lane < 0 || lane >= _lanes.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(lane), lane, "lane must be between 0 and " + (_lanes.Length - 1));
            }
        }
    }
}

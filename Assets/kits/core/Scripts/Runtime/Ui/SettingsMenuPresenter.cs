using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // SettingsMenuHost のポーズと設定の進みを SettingsMenuView に映し、キーボード・ゲームパッドの操作と、部品が返すマウスとタッチの操作を
    // Move・Select・Adjust・Decide・Back で進みに渡す。ページ・値・保存は SettingsMenuHost が持ち、ここは何も覚えない。
    // 取り返しがつかないと印を付けた命令だけは、確認ダイアログで「はい」を選んでから Decide する。
    public sealed class SettingsMenuPresenter : IDisposable
    {
        public const string LogTag = SettingsMenuLog.Tag;
        public const string ScreenId = "settingsMenu";
        public const string ConfirmQuestionKey = SettingsMenuSpec.LabelKeyPrefix + "confirm.question";
        public const string ConfirmYesKey = SettingsMenuSpec.LabelKeyPrefix + "confirm.yes";
        public const string ConfirmNoKey = SettingsMenuSpec.LabelKeyPrefix + "confirm.no";

        // 命令の文言キーにこれを付けたキーが表にあれば、その命令だけの問いにする (「タイトルに戻りますか？」など)。
        public const string ConfirmKeySuffix = ".confirm";

        public const float NavigateThreshold = ConfirmDialogPresenter.NavigateThreshold;
        public const float DefaultRepeatDelay = 0.4f;
        public const float DefaultRepeatInterval = 0.12f;

        // DirectionOf が返す倒しの軸。
        public const int NoAxis = 0;
        public const int VerticalAxis = 1;
        public const int HorizontalAxis = 2;

        private const int NoFrame = int.MinValue;

        private readonly SettingsMenuHost _host;
        private readonly Func<SettingsMenuView> _createView;
        private readonly Func<int> _frame;
        private SettingsMenuView _view;
        private SettingsMenuText _texts = new SettingsMenuText(null, null);
        private TextLookup _text;
        private Func<RebindSlot, string> _bindingDisplay;
        private float _repeatDelay = DefaultRepeatDelay;
        private float _repeatInterval = DefaultRepeatInterval;
        private int _heldAxis;
        private int _heldDirection;
        private float _nextRepeat;
        private int _openedFrame = NoFrame;
        private int _closedFrame = NoFrame;
        private int _closedByInputFrame = NoFrame;
        private int _openedByInputFrame = NoFrame;
        private int _capturedFrame = NoFrame;
        private bool _shown;
        private bool _awaitingShown;
        private bool _disposed;

        // createView と createConfirmView は部品が要るときに 1 度だけ呼ぶ。開かなければ部品を作らない。
        // frame は今のフレームの番号を返す。null なら Time.frameCount を読む。
        public SettingsMenuPresenter(SettingsMenuHost host, Func<SettingsMenuView> createView, Func<ConfirmDialogView> createConfirmView, Func<int> frame = null)
        {
            _host = host != null ? host : throw new ArgumentNullException(nameof(host));
            _createView = createView ?? throw new ArgumentNullException(nameof(createView));
            if (createConfirmView == null)
            {
                throw new ArgumentNullException(nameof(createConfirmView));
            }

            _frame = frame ?? (() => Time.frameCount);
            _text = new TextLookup(() => _texts);
            Screens = new ScreenStack();
            Dialog = new ConfirmDialog(Screens);
            Confirm = new ConfirmDialogPresenter(Dialog, createConfirmView);
            Confirm.Use(_text);

            _host.Opened += OnOpened;
            _host.Closed += OnClosed;
            _host.PageChanged += OnPageChanged;
            _host.ValueChanged += OnValueChanged;
            if (_host.IsOpen)
            {
                Screens.Push(ScreenId);
                Refresh();
            }
        }

        public SettingsMenuHost Host => _host;

        // 設定の画面と確認ダイアログを積む。入力を受けるのはいちばん上の画面だけ。
        public ScreenStack Screens { get; }

        public ConfirmDialog Dialog { get; }

        public ConfirmDialogPresenter Confirm { get; }

        public SettingsMenuText Text => _texts;

        public SettingsMenuView View
        {
            get
            {
                if (_view == null)
                {
                    _view = _createView() ?? throw new InvalidOperationException("the settings menu view factory returned null");
                    _view.Pointed += OnPointed;
                    _view.Clicked += OnClicked;
                    _view.Stepped += OnStepped;
                    _view.Dismissed += OnDismissed;
                    _view.Hide();
                    _shown = false;
                }

                return _view;
            }
        }

        // 方向を倒し続けたとき、最初に繰り返すまでの秒。
        public float RepeatDelay
        {
            get => _repeatDelay;
            set => _repeatDelay = Positive(value, nameof(RepeatDelay));
        }

        // 繰り返し始めた後、次に動かすまでの秒。
        public float RepeatInterval
        {
            get => _repeatInterval;
            set => _repeatInterval = Positive(value, nameof(RepeatInterval));
        }

        // 上下の倒しを行の移動 (Move の向き) に、左右を値の増減 (Adjust の向き) に分ける。倒していなければ axis は 0 を返す。
        public static int DirectionOf(Vector2 navigate, out int axis)
        {
            if (!(Mathf.Abs(navigate.x) > NavigateThreshold) && !(Mathf.Abs(navigate.y) > NavigateThreshold))
            {
                axis = NoAxis;
                return 0;
            }

            if (Mathf.Abs(navigate.y) >= Mathf.Abs(navigate.x))
            {
                axis = VerticalAxis;
                return navigate.y > 0f ? -1 : 1;
            }

            axis = HorizontalAxis;
            return navigate.x > 0f ? 1 : -1;
        }

        // game は先に見るゲームの文の表、language は既定の文を出す言語を返す。どちらも null でよく、開いている画面も引き直す。
        public void Use(Func<ITextSource> game, Func<GameLanguage> language)
        {
            _texts = new SettingsMenuText(game, language);
            Confirm.Show();
            Refresh();
        }

        // 割り当てたキーの名前を返す関数。null なら SettingsMenuHost.Bindings が PlayerBindings のときだけその名前を出す。
        public void Use(Func<RebindSlot, string> bindingDisplay)
        {
            _bindingDisplay = bindingDisplay;
            Refresh();
        }

        // 毎フレーム、ゲームが読んだ操作を渡す。何かを進めたら true を返す。
        public bool Handle(SettingsMenuInput input)
        {
            if (_disposed)
            {
                return false;
            }

            var frame = _frame();
            var menu = _host.Menu;
            var awaiting = menu != null && menu.IsAwaitingBinding;

            // 入力待ちを終えても値が変わらなければ ValueChanged が来ないので、待っているかが変わったら映し直す。
            if (_shown && awaiting != _awaitingShown)
            {
                Refresh();
            }

            // 入力待ちの間と、待ち終えた次のフレームまでは、割り当てに押したキー (Esc・Enter など) でほかの操作をしない。
            if (awaiting || PlayerBindings.IsCapturingInput)
            {
                _capturedFrame = frame;
                Hold(input);
                return false;
            }

            if (_capturedFrame != NoFrame && frame >= _capturedFrame && frame - _capturedFrame <= 1)
            {
                Hold(input);
                return false;
            }

            if (!_host.IsOpen)
            {
                Release();

                // 閉じたのと同じフレームの Pause で開き直さない。閉じる操作とゲームの Pause が同じキーのときに、閉じてすぐ開いてしまうため。
                if (!input.Pause || frame == _closedFrame || !_host.IsConfigured)
                {
                    return false;
                }

                _openedByInputFrame = frame;
                if (_host.Open())
                {
                    return true;
                }

                _openedByInputFrame = NoFrame;
                return false;
            }

            // 開いたのと同じフレームの戻るや Pause で閉じない。ゲームが同じキーで先に開いたときに、開いてすぐ閉じてしまうため。
            if (frame == _openedFrame)
            {
                Hold(input);
                return false;
            }

            if (Dialog.IsOpen)
            {
                Hold(input);
                return Confirm.Handle(input.Navigate, input.Submit, input.Cancel || input.Pause);
            }

            if (input.Cancel)
            {
                return AfterInput(_host.Back(), frame);
            }

            if (input.Pause)
            {
                return AfterInput(_host.Close(), frame);
            }

            if (input.Submit)
            {
                return Decide(frame);
            }

            return Navigate(input);
        }

        // 開いていれば部品に渡し直し、閉じていれば隠す。
        public void Refresh()
        {
            if (_disposed)
            {
                return;
            }

            var menu = _host.Menu;
            if (!_host.IsOpen || menu == null || !menu.IsOpen)
            {
                Hide();
                return;
            }

            View.Show(SettingsMenuViewState.Look(menu, _text, BindingDisplay(), !Dialog.IsOpen));
            _shown = true;
            _awaitingShown = menu.IsAwaitingBinding;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _host.Opened -= OnOpened;
            _host.Closed -= OnClosed;
            _host.PageChanged -= OnPageChanged;
            _host.ValueChanged -= OnValueChanged;
            if (_view != null)
            {
                _view.Pointed -= OnPointed;
                _view.Clicked -= OnClicked;
                _view.Stepped -= OnStepped;
                _view.Dismissed -= OnDismissed;
            }

            Confirm.Dispose();
            Dialog.Dispose();
        }

        private static float Positive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, name + " must be a positive number of seconds");
            }

            return value;
        }

        private Func<RebindSlot, string> BindingDisplay()
        {
            if (_bindingDisplay != null)
            {
                return _bindingDisplay;
            }

            return _host.Bindings is PlayerBindings bindings ? new Func<RebindSlot, string>(bindings.DisplayOf) : null;
        }

        private bool Navigate(SettingsMenuInput input)
        {
            var direction = DirectionOf(input.Navigate, out var axis);
            if (direction == 0)
            {
                Release();
                return false;
            }

            if (axis != _heldAxis || direction != _heldDirection)
            {
                _heldAxis = axis;
                _heldDirection = direction;
                _nextRepeat = input.Time + _repeatDelay;
            }
            else if (input.Time >= _nextRepeat)
            {
                _nextRepeat = input.Time + _repeatInterval;
            }
            else
            {
                return false;
            }

            var moved = axis == VerticalAxis ? _host.Move(direction) : _host.Adjust(direction);
            if (moved)
            {
                Refresh();
            }

            return moved;
        }

        // 今の倒しを押し続けているものとして覚え、離すまで動かさない。
        private void Hold(SettingsMenuInput input)
        {
            var direction = DirectionOf(input.Navigate, out var axis);
            if (direction == 0)
            {
                Release();
                return;
            }

            if (axis != _heldAxis || direction != _heldDirection)
            {
                _heldAxis = axis;
                _heldDirection = direction;
                _nextRepeat = input.Time + _repeatDelay;
            }
        }

        private void Release()
        {
            _heldAxis = NoAxis;
            _heldDirection = 0;
        }

        private bool Decide(int frame)
        {
            var item = _host.Menu?.FocusedItem;
            if (item == null)
            {
                return false;
            }

            if (item.Kind == SettingsMenuItemKind.Command && item.Irreversible)
            {
                Ask(item);
                return true;
            }

            return AfterInput(_host.Decide().Action != SettingsMenuAction.None, frame);
        }

        private void Ask(SettingsMenuItem item)
        {
            var own = item.LabelKey + ConfirmKeySuffix;
            var question = _texts.Contains(own) ? own : ConfirmQuestionKey;
            var id = item.Id;
            Dialog.Open(new ConfirmRequest(question, ConfirmYesKey, ConfirmNoKey, irreversible: true), answer => OnAnswered(id, answer));
            Refresh();
        }

        private void OnAnswered(string id, ConfirmAnswer answer)
        {
            if (answer == ConfirmAnswer.Yes && _host.IsOpen && _host.Menu.FocusedItem?.Id == id)
            {
                var frame = _frame();
                _host.Decide();
                AfterInput(true, frame);
                return;
            }

            if (answer == ConfirmAnswer.No)
            {
                Debug.Log($"{LogTag} kept '{id}' (answered no)");
            }

            Refresh();
        }

        private bool AfterInput(bool changed, int frame)
        {
            if (!_host.IsOpen)
            {
                _closedByInputFrame = frame;
            }

            Refresh();
            return changed;
        }

        private bool CanPoint()
        {
            var menu = _host.Menu;
            return _host.IsOpen && !Dialog.IsOpen && menu != null && !menu.IsAwaitingBinding && !PlayerBindings.IsCapturingInput;
        }

        private void Hide()
        {
            // 部品がシーンと一緒に壊れた後に閉じても、壊れた部品に触らない。
            if (!_shown || _view == null)
            {
                _shown = false;
                return;
            }

            _view.Hide();
            _shown = false;
        }

        private void OnOpened()
        {
            var frame = _frame();

            // 閉じる操作と同じフレームにゲームの Pause が開き直したら、閉じたままにする。開いた部品を 1 フレームも見せないよう、ここで閉じ直す。
            if (frame == _closedByInputFrame)
            {
                Debug.Log($"{LogTag} opened again on the frame it was closed; keeping it closed");
                _host.Close();
                return;
            }

            _openedFrame = frame;
            Release();
            if (!Screens.Contains(ScreenId))
            {
                Screens.Push(ScreenId);
            }

            Refresh();
        }

        private void OnClosed()
        {
            var frame = _frame();
            _closedFrame = frame;
            Release();

            // 確認ダイアログを積んだまま閉じられたら、ダイアログも下ろして「いいえ」として返す。
            while (Screens.Contains(ScreenId))
            {
                Screens.Back();
            }

            Hide();

            // 画面が入力で開いたのと同じフレームにゲームの Toggle が閉じたら、開いたままにする。1 回だけ開き直し、繰り返さない。
            // Toggle の最中だけに絞るのは、Use や無効化の後始末の Close で開き直すと、捨てられる状態に時間と入力の停止が残るため。
            if (frame == _openedByInputFrame && _host.IsToggling)
            {
                _openedByInputFrame = NoFrame;
                Debug.Log($"{LogTag} closed on the frame it was opened; keeping it open");
                _host.Open();
            }
        }

        private void OnPageChanged(SettingsMenuPage from, SettingsMenuPage to)
        {
            Refresh();
        }

        private void OnValueChanged(SettingsMenuItem item)
        {
            Refresh();
        }

        private void OnPointed(int row)
        {
            if (CanPoint() && _host.Select(row))
            {
                Refresh();
            }
        }

        private void OnClicked(int row)
        {
            if (!CanPoint())
            {
                return;
            }

            _host.Select(row);
            Decide(_frame());
        }

        private void OnStepped(int row, int direction)
        {
            if (!CanPoint())
            {
                return;
            }

            _host.Select(row);
            _host.Adjust(direction);
            Refresh();
        }

        private void OnDismissed()
        {
            if (CanPoint())
            {
                AfterInput(_host.Back(), _frame());
            }
        }
    }
}

using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 確認ダイアログの進み (ConfirmDialog) を ConfirmDialogView に見せ、キーボード・ゲームパッドの操作と、部品が返すマウスの操作を進みに渡す。
    // どのアクションを読むかはゲームごとに違うので、キーやパッドは Handle に読んだ値を渡してもらう。
    public sealed class ConfirmDialogPresenter : IDisposable
    {
        public const string StandInName = "ConfirmDialog (stand-in)";

        // 倒したとみなすスティックと方向キーの大きさ。ゲームパッドのスティックの遊びで動かないよう半分より大きくする。
        public const float NavigateThreshold = 0.5f;

        private readonly Func<ConfirmDialogView> _createView;
        private ConfirmDialogView _view;
        private TextLookup _text = new TextLookup(null);
        private int _heldStep;
        private bool _shown;
        private bool _disposed;

        // createView は部品が要るときに 1 度だけ呼ぶ。ダイアログを 1 度も開かなければ部品を作らない。
        public ConfirmDialogPresenter(ConfirmDialog dialog, Func<ConfirmDialogView> createView)
        {
            Dialog = dialog ?? throw new ArgumentNullException(nameof(dialog));
            _createView = createView ?? throw new ArgumentNullException(nameof(createView));
            Dialog.Opened += OnOpened;
            Dialog.Moved += OnMoved;
            Dialog.Answered += OnAnswered;
            Dialog.Screens.Changed += OnScreensChanged;
        }

        public ConfirmDialog Dialog { get; }

        public ConfirmDialogView View
        {
            get
            {
                if (_view == null)
                {
                    _view = _createView() ?? throw new InvalidOperationException("the confirm dialog view factory returned null");
                    _view.Pointed += OnPointed;
                    _view.Clicked += OnClicked;
                    _view.Dismissed += OnDismissed;
                    _view.Hide();
                    _shown = false;
                }

                return _view;
            }
        }

        // 問い・はい・いいえをこれで引く。開いているダイアログも引き直す。
        public void Use(TextLookup text)
        {
            _text = text ?? throw new ArgumentNullException(nameof(text));
            Show();
        }

        public void Use(ITextSource source)
        {
            Use(new TextLookup(() => source));
        }

        public bool Move(int step)
        {
            return Dialog.Move(step);
        }

        public bool Submit()
        {
            return Dialog.Submit();
        }

        public bool Cancel()
        {
            return Dialog.Cancel();
        }

        // 毎フレーム、ゲームが読んだ移動 (方向キー・スティック) と、決定と戻るをこのフレームに押したかを渡す。何かを進めたら true を返す。
        // 倒し続けても 1 度しか動かさないのは、選ぶ物が 2 つしかなく、繰り返すと指が離れるまで行き来してしまうため。
        public bool Handle(Vector2 navigate, bool submitPressed, bool cancelPressed)
        {
            var step = StepOf(navigate);
            var moved = false;
            if (step != 0 && step != _heldStep)
            {
                moved = Dialog.Move(step);
            }

            _heldStep = step;
            if (cancelPressed)
            {
                return Dialog.Cancel() || moved;
            }

            if (submitPressed)
            {
                return Dialog.Submit() || moved;
            }

            return moved;
        }

        // 上と左は「はい」の側へ、下と右は「いいえ」の側へ動かす。
        public static int StepOf(Vector2 navigate)
        {
            if (!(Mathf.Abs(navigate.x) > NavigateThreshold) && !(Mathf.Abs(navigate.y) > NavigateThreshold))
            {
                return 0;
            }

            if (Mathf.Abs(navigate.y) >= Mathf.Abs(navigate.x))
            {
                return navigate.y > 0f ? -1 : 1;
            }

            return navigate.x < 0f ? -1 : 1;
        }

        // 開いている間は部品に渡し直し、閉じていれば隠す。
        public void Show()
        {
            // 下を見せない画面が上に積まれている間は、部品を描かない。描くと GUI.depth の差で上の画面を覆う。
            if (_disposed || !Dialog.IsOpen || !Dialog.Screens.IsVisible(Dialog.ScreenId))
            {
                Hide();
                return;
            }

            View.Show(ConfirmDialogState.Look(_text, Dialog.Request, Dialog.Selected, Dialog.AcceptsInput));
            _shown = true;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            Dialog.Opened -= OnOpened;
            Dialog.Moved -= OnMoved;
            Dialog.Answered -= OnAnswered;
            Dialog.Screens.Changed -= OnScreensChanged;
            if (_view != null)
            {
                _view.Pointed -= OnPointed;
                _view.Clicked -= OnClicked;
                _view.Dismissed -= OnDismissed;
            }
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

        private void OnOpened(ConfirmRequest request)
        {
            // _heldStep を戻さないのは、開く前から倒していた向きを、ニュートラルに戻るまで新しい入力として扱わないため。
            Show();
        }

        private void OnMoved(ConfirmAnswer answer)
        {
            Show();
        }

        private void OnAnswered(ConfirmRequest request, ConfirmAnswer answer)
        {
            Hide();
        }

        // 上に別の画面を積まれたり戻ったりしたら、受け付けるかを見せ直す。
        private void OnScreensChanged(ScreenStackChange change)
        {
            if (Dialog.IsOpen)
            {
                Show();
            }
        }

        private void OnPointed(ConfirmAnswer answer)
        {
            Dialog.Select(answer);
        }

        private void OnClicked(ConfirmAnswer answer)
        {
            Dialog.Answer(answer);
        }

        private void OnDismissed()
        {
            Dialog.Cancel();
        }
    }
}

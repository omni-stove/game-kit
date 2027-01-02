using System;

namespace GameKit.Core
{
    // 確認ダイアログの進み方。要求を受けたら画面スタックに積み、はい・いいえを選ばせて、答えを 1 度だけ返す。
    // 下の画面の上に重ねて出すので、下を見せたまま積む。入力を受けるのはダイアログがいちばん上にある間だけ。
    public sealed class ConfirmDialog : IDisposable
    {
        public const string DefaultScreenId = "confirm";

        private readonly ScreenStack _screens;
        private Action<ConfirmAnswer> _onAnswer;
        private bool _disposed;

        public ConfirmDialog(ScreenStack screens, string screenId = DefaultScreenId)
        {
            _screens = screens ?? throw new ArgumentNullException(nameof(screens));
            ScreenId = SpecLists.Id(screenId, nameof(screenId));
            _screens.Changed += OnScreensChanged;
        }

        // 要求を受けて画面に積んだ。
        public event Action<ConfirmRequest> Opened;

        // 選んでいる答えが変わった。
        public event Action<ConfirmAnswer> Moved;

        // 答えが決まった。画面から下ろした後に知らせる。
        public event Action<ConfirmRequest, ConfirmAnswer> Answered;

        public ScreenStack Screens => _screens;

        public string ScreenId { get; }

        // 答えを待っている要求。待っていなければ null
        public ConfirmRequest Request { get; private set; }

        public bool IsOpen => Request != null;

        // 答えを受け付けるか。上に別の画面を積んでいる間は受け付けない。
        public bool AcceptsInput => IsOpen && _screens.Accepts(ScreenId);

        public ConfirmAnswer Selected { get; private set; } = ConfirmAnswer.Yes;

        // onAnswer は答えが決まったときに 1 度だけ呼ぶ。答えを待っている間に別の要求を受けると、どちらに答えたかが分からなくなるので断る。
        public void Open(ConfirmRequest request, Action<ConfirmAnswer> onAnswer = null)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(ConfirmDialog));
            }

            if (IsOpen)
            {
                throw new InvalidOperationException("the confirm dialog is already waiting for an answer");
            }

            Request = request;
            _onAnswer = onAnswer;
            Selected = request.InitialAnswer;
            try
            {
                _screens.Push(ScreenId, showsBelow: true, selected: (int)Selected);
            }
            catch
            {
                Request = null;
                _onAnswer = null;
                throw;
            }

            Opened?.Invoke(request);
        }

        // はいといいえの 2 つしかないので、端で止めずに反対へ回す。受け付けなければ false を返す。
        public bool Move(int step)
        {
            if (!AcceptsInput || step == 0)
            {
                return false;
            }

            return Select((ConfirmAnswer)MenuFocus.Move((int)Selected, step, 2));
        }

        // マウスで指した答えを選ぶ。受け付けなければ false を返す。
        public bool Select(ConfirmAnswer answer)
        {
            if (!AcceptsInput || !IsAnswer(answer))
            {
                return false;
            }

            if (answer == Selected)
            {
                return true;
            }

            Selected = answer;
            _screens.Select((int)answer);
            Moved?.Invoke(answer);
            return true;
        }

        public bool Submit()
        {
            return Answer(Selected);
        }

        // 閉じる操作 (戻るボタン・Esc・枠の外を押す) は「いいえ」として返す。
        public bool Cancel()
        {
            return Answer(ConfirmAnswer.No);
        }

        // 受け付けない、または答えを返し終えていれば false を返す。
        public bool Answer(ConfirmAnswer answer)
        {
            if (!AcceptsInput || !IsAnswer(answer))
            {
                return false;
            }

            var request = Request;
            var onAnswer = Take();
            // Take で要求を外してから下ろす。下ろしたことを OnScreensChanged が受けても、同じ要求に 2 度答えないようにするため。
            _screens.Back();
            Notify(request, onAnswer, answer);
            return true;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _screens.Changed -= OnScreensChanged;
        }

        private static bool IsAnswer(ConfirmAnswer answer)
        {
            return answer == ConfirmAnswer.Yes || answer == ConfirmAnswer.No;
        }

        private Action<ConfirmAnswer> Take()
        {
            var onAnswer = _onAnswer;
            Request = null;
            _onAnswer = null;
            return onAnswer;
        }

        private void Notify(ConfirmRequest request, Action<ConfirmAnswer> onAnswer, ConfirmAnswer answer)
        {
            Selected = answer;
            Answered?.Invoke(request, answer);
            onAnswer?.Invoke(answer);
        }

        // ダイアログの外から画面を閉じられた (すべて閉じる・置き換える・シーンを移る) ときも、閉じる操作と同じく「いいえ」を返す。
        private void OnScreensChanged(ScreenStackChange change)
        {
            if (!IsOpen || _screens.Contains(ScreenId))
            {
                return;
            }

            var request = Request;
            Notify(request, Take(), ConfirmAnswer.No);
        }
    }
}

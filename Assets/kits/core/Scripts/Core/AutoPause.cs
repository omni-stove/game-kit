using System;

namespace GameKit.Core
{
    // 開くかどうかだけを決め、閉じる判定を持たないのは、戻ったときに自動で再開すると、席を離れたままのプレイヤーや
    // 繋ぎ直す前のコントローラーのまま試合が動き出すため。閉じるのはいつもプレイヤーの操作にする。
    public sealed class AutoPause
    {
        private AutoPauseSpec _spec;

        public AutoPause(AutoPauseSpec spec)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public AutoPauseSpec Spec
        {
            get => _spec;
            set => _spec = value ?? throw new ArgumentNullException(nameof(value));
        }

        public int? UsedDeviceId { get; private set; }

        public void NoteUsed(int deviceId)
        {
            UsedDeviceId = deviceId;
        }

        public bool ShouldOpen(AutoPauseCause cause, bool isOpen)
        {
            return !isOpen && _spec.Pauses(cause);
        }

        // 起動したときと戻ったときにも呼ばれるので、失ったときだけを見る。
        public bool OnFocusChanged(bool hasFocus, bool isOpen)
        {
            return !hasFocus && ShouldOpen(AutoPauseCause.FocusLost, isOpen);
        }

        public bool OnSuspendChanged(bool suspended, bool isOpen)
        {
            return suspended && ShouldOpen(AutoPauseCause.AppSuspended, isOpen);
        }

        // 触っていない機器が外れても遊びは続けられるので、最後に使った機器のときだけ開く。
        // 外れた後も覚えたままにするのは、繋ぎ直して何も押さないうちにまた外れたときも、まだ使っていた機器だから。
        public bool OnDeviceLost(int deviceId, bool isOpen)
        {
            return UsedDeviceId == deviceId && ShouldOpen(AutoPauseCause.ControllerLost, isOpen);
        }
    }
}

using UnityEngine;

namespace GameKit.Runtime
{
    // 1 フレームに読んだメニューの操作。どのアクションやキーを読むかはゲームごとに違うので、読んだ値だけを SettingsMenuPresenter に渡す。
    public readonly struct SettingsMenuInput
    {
        public SettingsMenuInput(Vector2 navigate, bool submit, bool cancel, bool pause, float time)
        {
            Navigate = navigate;
            Submit = submit;
            Cancel = cancel;
            Pause = pause;
            Time = time;
        }

        // 方向キー・スティックの倒し。上下で行を選び、左右で値を変える。
        public Vector2 Navigate { get; }

        // 決定をこのフレームに押した。
        public bool Submit { get; }

        // 戻るをこのフレームに押した。開いた最初のページでは閉じる。
        public bool Cancel { get; }

        // ゲームの Pause をこのフレームに押した。閉じていれば開き、開いていれば閉じる。
        public bool Pause { get; }

        // 押し続けたときの繰り返しに使う、止めた時間に左右されない秒 (Time.unscaledTime)。
        public float Time { get; }
    }
}

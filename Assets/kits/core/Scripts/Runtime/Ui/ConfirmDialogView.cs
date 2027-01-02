using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 確認ダイアログの見た目 (uGUI・UI Toolkit・TextMeshPro) はゲームごとに違うので、Prefab に付けたこの部品だけをゲームから呼ぶ。
    // 受け取るのは表で引いた後の文 (ConfirmDialogState)。マウスやタッチで指した・押した答えは、差し替えた部品も Notify で返す。
    public abstract class ConfirmDialogView : MonoBehaviour
    {
        // 指した答え。選ぶだけで、まだ答えない。
        public event Action<ConfirmAnswer> Pointed;

        // 押した答え。
        public event Action<ConfirmAnswer> Clicked;

        // 枠の外を押すなど、答えを選ばずに閉じた。
        public event Action Dismissed;

        public abstract void Show(ConfirmDialogState state);

        public abstract void Hide();

        protected void NotifyPointed(ConfirmAnswer answer)
        {
            Pointed?.Invoke(answer);
        }

        protected void NotifyClicked(ConfirmAnswer answer)
        {
            Clicked?.Invoke(answer);
        }

        protected void NotifyDismissed()
        {
            Dismissed?.Invoke();
        }
    }
}

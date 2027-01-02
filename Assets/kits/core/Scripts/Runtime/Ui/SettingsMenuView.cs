using System;
using UnityEngine;

namespace GameKit.Runtime
{
    // ポーズと設定の画面の見た目 (uGUI・UI Toolkit・TextMeshPro) はゲームごとに違うので、Prefab に付けたこの部品だけをゲームから呼ぶ。
    // 受け取るのは表で引いた後の文 (SettingsMenuViewState)。マウスやタッチで指した・押した行は、差し替えた部品も Notify で返す。
    // 進み (どのページか・値・保存) は持たず、返した操作は SettingsMenuPresenter が SettingsMenuHost に渡す。
    public abstract class SettingsMenuView : MonoBehaviour
    {
        // 指した行の番号。選ぶだけで、まだ決めない。
        public event Action<int> Pointed;

        // 押した行の番号。
        public event Action<int> Clicked;

        // 行の番号と向き (-1 で減らす、1 で増やす)。増減の印を押した。
        public event Action<int, int> Stepped;

        // 枠の外を押すなど、戻る操作をした。
        public event Action Dismissed;

        public abstract void Show(SettingsMenuViewState state);

        public abstract void Hide();

        protected void NotifyPointed(int row)
        {
            Pointed?.Invoke(row);
        }

        protected void NotifyClicked(int row)
        {
            Clicked?.Invoke(row);
        }

        protected void NotifyStepped(int row, int direction)
        {
            Stepped?.Invoke(row, direction);
        }

        protected void NotifyDismissed()
        {
            Dismissed?.Invoke();
        }
    }
}

using UnityEngine;

namespace Rpg.Runtime
{
    // メニューの画面 (一覧・仲間のステータスと差・所持金・説明) の見た目はゲームごとに違うので、Prefab に付けたこの部品だけをメニューの画面から呼ぶ。
    public abstract class MenuView : MonoBehaviour
    {
        public abstract void Show(MenuScreenState state);

        public abstract void Hide();
    }
}

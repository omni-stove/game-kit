using UnityEngine;

namespace GameKit.Runtime
{
    // 見出し・行・指している行・添える文の一覧 (タイトル・セーブとロード・調査の移動先や証拠品など) の見た目はゲームごとに違うので、Prefab に付けたこの部品だけをゲームから呼ぶ。
    // 受け取るのは TextLookup で引いた後の文 (ListMenuState.Look)。
    public abstract class ListMenuView : MonoBehaviour
    {
        public abstract void Show(ListMenuState state);

        public abstract void Hide();
    }
}

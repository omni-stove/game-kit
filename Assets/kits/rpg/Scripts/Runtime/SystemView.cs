using UnityEngine;

namespace Rpg.Runtime
{
    // タイトル・セーブとロードの一覧・全滅・クリアの画面の見た目はゲームごとに違うので、Prefab に付けたこの部品だけを冒険 (Adventure) から呼ぶ。
    public abstract class SystemView : MonoBehaviour
    {
        public abstract void Show(SystemScreenState state);

        public abstract void Hide();
    }
}

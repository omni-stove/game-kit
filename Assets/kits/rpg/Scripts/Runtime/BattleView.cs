using UnityEngine;

namespace Rpg.Runtime
{
    // 戦闘の画面 (仲間の HP と MP・指示の一覧・出来事の文・ダメージの数) の見た目はゲームごとに違うので、Prefab に付けたこの部品だけを戦闘の画面から呼ぶ。
    public abstract class BattleView : MonoBehaviour
    {
        public abstract void Show(BattleScreenState state);

        public abstract void Hide();
    }
}

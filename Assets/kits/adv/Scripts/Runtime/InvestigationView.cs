using UnityEngine;

namespace Adv.Runtime
{
    // 調査の画面の見た目はゲームごとに違うので、Prefab に付けたこの部品だけをブートストラップから呼ぶ。
    // 背景はブートストラップが NovelStageView に出すので、ここでは調べる所のカーソルと調べた印だけを描く。
    public abstract class InvestigationView : MonoBehaviour
    {
        public abstract void Show(InvestigationScreen screen);

        public abstract void Hide();
    }
}

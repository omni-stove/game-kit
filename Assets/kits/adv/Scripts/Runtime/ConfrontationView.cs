using UnityEngine;

namespace Adv.Runtime
{
    // 対決の画面 (証言の文・推理の空欄・ゲージ・ゲームオーバー) の見た目はゲームごとに違うので、Prefab に付けたこの部品だけをブートストラップから呼ぶ。
    public abstract class ConfrontationView : MonoBehaviour
    {
        public abstract void Show(ConfrontationScreen screen);

        public abstract void Hide();
    }
}

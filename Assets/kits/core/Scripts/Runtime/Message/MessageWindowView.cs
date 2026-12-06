using UnityEngine;

namespace GameKit.Runtime
{
    // 窓の見た目 (uGUI・UI Toolkit・TextMeshPro) はゲームごとに違うので、Prefab に付けたこの部品だけを MessageWindow から呼ぶ。
    // 受け取るのは TextLookup で引いた後の文で、何をいつ見せるかは MessageWindow が決める。
    public abstract class MessageWindowView : MonoBehaviour
    {
        // speaker が空なら地の文。waitingForAdvance は送り待ちの印を出すか。
        public abstract void Show(string speaker, string body, bool waitingForAdvance);

        public abstract void Hide();
    }
}

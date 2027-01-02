using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 窓の見た目 (uGUI・UI Toolkit・TextMeshPro) はゲームごとに違うので、Prefab に付けたこの部品だけを MessageWindow から呼ぶ。
    // 受け取るのは TextLookup で引いた後の文で、何をいつ見せるかは MessageWindow が決める。
    public abstract class MessageWindowView : MonoBehaviour
    {
        // speaker が空なら地の文。waitingForAdvance は送り待ちの印を出すか。
        public abstract void Show(string speaker, string body, bool waitingForAdvance);

        // MessageWindow はこちらを呼ぶ。abstract にしないのは、ルビを出さない窓が今のまま記法を除いた文だけを受け取れるようにするため。
        public virtual void ShowRuby(RubyText speaker, RubyText body, bool waitingForAdvance)
        {
            Show((speaker ?? RubyText.Empty).Body, (body ?? RubyText.Empty).Body, waitingForAdvance);
        }

        public abstract void Hide();

        // 文字の大きさなど、保存した見やすさの設定。abstract にしないのは、設定を映さない窓が今のまま何もしなくて済むようにするため。
        public virtual void Use(AccessibilitySettings accessibility)
        {
        }
    }
}

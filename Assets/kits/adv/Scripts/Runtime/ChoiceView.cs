using System.Collections.Generic;
using UnityEngine;

namespace Adv.Runtime
{
    // 選択肢の見た目 (uGUI・UI Toolkit・TextMeshPro) はゲームごとに違うので、Prefab に付けたこの部品だけをブートストラップから呼ぶ。
    // 受け取るのは TextLookup で引いた後の文で、どれをいつ見せるかはブートストラップが決める。
    public abstract class ChoiceView : MonoBehaviour
    {
        // selected は options の中の今指している番号
        public abstract void Show(IReadOnlyList<string> options, int selected);

        public abstract void Hide();
    }
}

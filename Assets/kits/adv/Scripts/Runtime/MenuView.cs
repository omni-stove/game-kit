using System.Collections.Generic;
using UnityEngine;

namespace Adv.Runtime
{
    // 調査と対決で開く一覧 (移動先・人物・話題・証拠品・推理の候補) の見た目はゲームごとに違うので、Prefab に付けたこの部品だけをブートストラップから呼ぶ。
    // 受け取るのは TextLookup で引いた後の文。
    public abstract class MenuView : MonoBehaviour
    {
        // selected は rows の中の今指している番号。detail は指している項目の説明で、空なら出さない。
        public abstract void Show(string title, IReadOnlyList<string> rows, int selected, string detail);

        public abstract void Hide();
    }
}

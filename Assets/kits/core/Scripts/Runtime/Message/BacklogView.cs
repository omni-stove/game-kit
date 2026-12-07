using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Runtime
{
    // バックログの見た目はゲームごとに違うので、Prefab に付けたこの部品だけをゲームから呼ぶ。
    // 受け取るのは TextLookup で引いた後の文 (BacklogLine.Of) で、開いた後に言語を替えても次に開くときに今の言語で引き直す。
    public abstract class BacklogView : MonoBehaviour
    {
        // lines は新しい順。selected は lines の中の今指している番号 (0 が最も新しい)。
        public abstract void Show(IReadOnlyList<BacklogLine> lines, int selected);

        public abstract void Hide();
    }
}

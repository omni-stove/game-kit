using UnityEngine;

namespace GameKit.Runtime.Tests
{
    // AddComponent で付けるには MonoBehaviour を同じ名前のファイルに置く必要があるので、テストのクラスの中に入れずにここへ置く。
    public sealed class PauseBehaviour : MonoBehaviour, IPauseState
    {
        public bool Open { get; set; }

        public bool IsOpen => Open;
    }
}

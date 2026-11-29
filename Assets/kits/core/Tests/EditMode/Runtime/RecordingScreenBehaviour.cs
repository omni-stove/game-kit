using UnityEngine;

namespace GameKit.Runtime.Tests
{
    // AddComponent で付けるには MonoBehaviour を同じ名前のファイルに置く必要があるので、テストのクラスの中に入れずにここへ置く。
    public sealed class RecordingScreenBehaviour : MonoBehaviour, ILoadingScreen
    {
        public int Count { get; private set; }

        public float Darkness { get; private set; }

        public float Progress { get; private set; }

        public void Show(float darkness, float progress)
        {
            Count++;
            Darkness = darkness;
            Progress = progress;
        }
    }
}

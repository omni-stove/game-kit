namespace GameKit.Core
{
    // ゲームの流れはシーンを Id で呼び、エンジンに渡すシーンのパスはデータに置く。シーンを動かしたり名前を変えたりしても、呼ぶ側を書き換えずに済ませるため。
    public sealed class SceneEntry
    {
        public SceneEntry(string id, string scenePath)
        {
            Id = SpecLists.Id(id, nameof(id));
            ScenePath = SpecLists.Id(scenePath, nameof(scenePath));
        }

        public string Id { get; }

        public string ScenePath { get; }
    }
}

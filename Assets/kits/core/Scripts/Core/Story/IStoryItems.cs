namespace GameKit.Core
{
    // 持ち物の形はゲームごとに違う (Inventory・証拠の一覧・RPG の袋) ので、授受の命令はこの口だけを使う。
    public interface IStoryItems
    {
        int CountOf(string itemId);

        int RoomFor(string itemId);

        // 実際に増やした数を返す。
        int Add(string itemId, int count);

        // 実際に減らした数を返す。
        int Remove(string itemId, int count);
    }
}

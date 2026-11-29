namespace GameKit.Runtime
{
    public interface ICheckpointSaver
    {
        // CheckpointTrigger が自分の頭を持たないのは、入口ごとにログの分野 (キャンペーン・ステージなど) が違うため。
        string LogTag { get; }

        bool SaveAt(string checkpointId);
    }
}

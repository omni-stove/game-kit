using GameKit.Core;

namespace GameKit.Runtime
{
    // WorldStateRestorer が台帳を直接持たないのは、どのセーブ (キャンペーン・ステージなど) の台帳かを入口ごとに決めるため。
    public interface IWorldStateSource
    {
        WorldStateLedger WorldState { get; }
    }
}

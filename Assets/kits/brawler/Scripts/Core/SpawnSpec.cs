using GameKit.Core;

namespace Brawler.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    // 位置は区画の中に限らない。画面の外から歩いて入ってくる敵を置けるようにするため。
    public sealed class SpawnSpec
    {
        public SpawnSpec(string enemy, float x, float z, bool boss = false)
        {
            Enemy = SpecLists.Id(enemy, nameof(enemy));
            X = SpecGuard.Finite(x, nameof(x));
            Z = SpecGuard.Finite(z, nameof(z));
            Boss = boss;
        }

        public string Enemy { get; }

        public float X { get; }

        public float Z { get; }

        public bool Boss { get; }
    }
}

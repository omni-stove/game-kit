using System;
using GameKit.Core;
using GameKit.World;

namespace Brawler.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    // 位置は区画の中に限らない。画面の外から歩いて入ってくる敵を置けるようにするため。
    public sealed class SpawnSpec
    {
        public SpawnSpec(string enemy, float x, float z, bool boss = false)
        {
            Enemy = SpecLists.Id(enemy, nameof(enemy));
            X = Finite(x, nameof(x));
            Z = Finite(z, nameof(z));
            Boss = boss;
        }

        public string Enemy { get; }

        public float X { get; }

        public float Z { get; }

        public bool Boss { get; }

        internal static float Finite(float value, string paramName)
        {
            if (!WorldGeometry.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be finite");
            }

            return value;
        }
    }
}

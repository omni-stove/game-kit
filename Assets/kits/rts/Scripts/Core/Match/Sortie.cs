using System.Numerics;

namespace Rts.Core
{
    // 敵を撃ちながら動く命令 (攻撃しながらの移動・その場を守る・巡回・攻撃) が刻みをまたいで持つ値。
    internal sealed class Sortie
    {
        public Sortie(Trip trip)
        {
            Trip = trip;
        }

        // 向かっている道のり。巡回では行きと帰りを入れ替える。
        public Trip Trip { get; set; }

        // 撃ち合っている相手。いなければ 0。
        public int TargetId { get; set; }

        // 巡回で帰る場所と、その場を守る場所。
        public Vector2 Home { get; set; }

        // 巡回の行きの道のり。
        public Trip Away { get; set; }

        // 攻撃の命令で、相手を最後に見た場所。
        public Vector2 LastSeen { get; set; }
    }
}

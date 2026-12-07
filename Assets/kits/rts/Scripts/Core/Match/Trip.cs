using System.Numerics;
using GameKit.Navigation;

namespace Rts.Core
{
    // 1 体が 1 つの場所へ向かう道のり。anchor は流れ場を作るマスで、組で動くときは組の目的地のマスにして流れ場を分け合う。
    internal sealed class Trip
    {
        public Trip(Vector2 goal, Cell anchor)
        {
            Goal = goal;
            Anchor = anchor;
            Restart();
        }

        public Vector2 Goal { get; }

        public Cell Anchor { get; }

        // これまでで最も目的地に近づいたときの残り。
        public float Best { get; set; }

        // Best を縮められずに過ぎた刻みの数。
        public int Stalled { get; set; }

        // 撃ち合いで止まった後に、止まっていた刻みを進めなかったことに数えないよう戻す。
        public void Restart()
        {
            Best = float.PositiveInfinity;
            Stalled = 0;
        }
    }
}

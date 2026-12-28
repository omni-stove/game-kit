using System.Numerics;

namespace GameKit.Samples.Arena.Core
{
    // 入力の型にせず世界の向きで返すのは、スティックの向きの取り方 (機体の向き基準かカメラ基準か) を試合をつなぐ側が決めるため。
    public readonly struct LockOnIntent
    {
        public LockOnIntent(Vector3 move, bool jump, bool dash, string fireSlotId)
        {
            Move = move;
            Jump = jump;
            Dash = dash;
            FireSlotId = fireSlotId;
        }

        public static LockOnIntent None => default;

        // 水平の長さ 1 の向きか、止まるなら 0。
        public Vector3 Move { get; }

        public bool Jump { get; }

        public bool Dash { get; }

        // 撃たないなら null。
        public string FireSlotId { get; }
    }
}

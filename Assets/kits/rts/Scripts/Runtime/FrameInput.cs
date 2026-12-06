using UnityEngine;

namespace Rts.Runtime
{
    // 1 フレーム分の操作。入力機器から読むのは Controls だけにし、ブートストラップはこれを受けて進める。EditMode のテストから Play と同じ手順で進めるため。
    // 画面の座標は Input System と同じく左下を原点にしたピクセル。
    // 名前を PlayerInput にしないのは、Input System の PlayerInput と同じファイルで取り違えないため。
    public struct FrameInput
    {
        public Vector2 Pointer;

        // カーソルがウィンドウの中にあり、ウィンドウが前にあるか。外にあるときに画面の端で動かないようにするため。
        public bool PointerInside;

        public Vector2 ScreenSize;

        public bool SelectPressed;
        public bool SelectHeld;
        public bool SelectReleased;
        public bool CommandPressed;

        // 選択に足す・命令を列の後ろに足す。
        public bool Additive;

        // 数字の組に覚える。
        public bool GroupModifier;

        // 押した数字の組 (1〜9)。押していなければ 0。
        public int Group;

        public Vector2 Pan;
        public float Rotate;

        // ホイールの目盛りの数。正で近づく。
        public float Zoom;

        public bool AttackMove;
        public bool Patrol;
        public bool Stop;
        public bool Hold;
        public bool Build;
        public bool Train;
        public bool Cancel;
    }
}

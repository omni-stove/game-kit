using System;

namespace GameKit.World
{
    // CapsuleContacts の Sides と違い横の壁を向き (Left と Right が X、Back と Front が Z) ごとに分ける。壁ずりや壁蹴りでどちらの壁から離れるかを決めるため。
    // Above と Below の値は CapsuleContacts とそろえる。
    [Flags]
    public enum BoxContacts
    {
        None = 0,

        Above = 2,

        Below = 4,

        Left = 8,

        Right = 16,

        Back = 32,

        Front = 64,

        Sides = Left | Right | Back | Front,
    }
}

using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace GameKit.Samples.Arena.Core
{
    // 試合の型を直に受けないのは、1 対 1 にも陣営戦にも、試合をつなぐ側が同じ語彙の思考を差し込めるようにするため。
    public interface ILockOnView
    {
        // 試合が進んでいて自機が倒れていない間だけ true。false の間は思考が木を回さない。
        bool IsInPlay { get; }

        LockOnSelf Self { get; }

        // 自機の下の床の世界 Y。跳んで足が浮いても、弾が床へ落ちるまでの高さをここから測る。
        float FloorY { get; }

        // 狙える敵だけを並べる。倒れた敵や味方を入れると、そこへ寄って撃とうとしてしまう。
        IReadOnlyList<LockOnFoe> Foes { get; }

        // 自機に当たりうる弾だけを並べる。味方の弾を入れると、当たらない弾まで避けてしまう。
        IReadOnlyList<Projectile> Projectiles { get; }

        // 陰に入る先の候補にする障害物。
        IReadOnlyList<Aabb3> Obstacles { get; }

        // 弾を止める壁や障害物に、origin から direction へ maxDistance までに当たれば true。
        bool Raycast(Vector3 origin, Vector3 direction, float maxDistance);

        // 自機の足元をこの位置に置いたとき、床の外へ出ず壁にも障害物にも食い込まなければ true。
        bool CanStand(Vector3 feet);

        // 装備していない枠や撃てない枠なら false。
        bool TryGetWeapon(string slotId, out LockOnWeapon weapon);
    }
}

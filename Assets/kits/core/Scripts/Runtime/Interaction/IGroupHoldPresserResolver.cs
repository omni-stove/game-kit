using UnityEngine;

namespace GameKit.Runtime
{
    public interface IGroupHoldPresserResolver
    {
        // 押す人を返させるのは、1 人が複数の Collider を持つときに同じ人として数えられるよう、まとめ方もゲームに決めさせるため。
        bool TryResolvePresser(Collider other, out GameObject presser);
    }
}

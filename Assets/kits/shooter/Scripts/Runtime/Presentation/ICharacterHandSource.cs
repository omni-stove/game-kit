using GameKit.Runtime;
using UnityEngine;

namespace Shooter.Runtime
{
    public interface ICharacterHandSource
    {
        bool TryGetGrip(bool right, out HandGrip grip);

        // space は grip が付いて動く物で、無ければ null。fingerCurlDegrees が null なら腕の設定の角度で握る。
        // 握りしか返さない実装を書き直さずに済むよう、既定では握りだけを返す。
        bool TryGetGrip(bool right, out HandGrip grip, out Transform space, out float? fingerCurlDegrees)
        {
            space = null;
            fingerCurlDegrees = null;
            return TryGetGrip(right, out grip);
        }
    }
}

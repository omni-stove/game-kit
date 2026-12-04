using System.Numerics;
using GameKit.Core;

namespace Shooter.Core
{
    // 相手が何で囮を出すか (乗り物のフレア・ほかの仕掛け) は場所で違うので、捕捉と誘導弾には問い合わせ方だけを渡す。
    // 捕捉が引く TryLure は core の ILockOnLure に置き、誘導弾だけが要る TryLocate をここに足す。
    public interface ILockOnDecoy : ILockOnLure
    {
        // 一度誘われた弾が近づくにつれ囮と相手の見える角度が開いても、囮を追い続けられるよう、囮の今の位置を Id で引く。消えていれば false。
        bool TryLocate(int decoyId, out Vector3 decoyPoint);
    }
}

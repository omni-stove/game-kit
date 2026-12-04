using System.Numerics;

namespace GameKit.Core
{
    // 何で捕捉を逸らすか (フレア・煙・ほかの仕掛け) はゲームごとに違うので、捕捉には問い合わせ方だけを渡す。
    public interface ILockOnLure
    {
        // seeker から target を狙う向きの近くに囮があれば、その囮を返す。
        bool TryLure(Vector3 seeker, Vector3 target, out int decoyId, out Vector3 decoyPoint);
    }
}

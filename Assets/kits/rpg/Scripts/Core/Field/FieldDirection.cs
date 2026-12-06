namespace Rpg.Core
{
    // 向きはフラグの値で保存するので、フラグを立てていない (0) ときに既定の下向きになるよう Down を先に置く。
    public enum FieldDirection
    {
        Down,
        Left,
        Right,
        Up,
    }
}

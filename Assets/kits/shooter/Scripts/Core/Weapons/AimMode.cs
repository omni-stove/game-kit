namespace Shooter.Core
{
    public enum AimMode
    {
        Sights,

        // 構えの進み具合は Sights と同じに動かし、銃を目へ寄せる見た目と照準器だけを使わない。
        Steady,

        None,
    }
}

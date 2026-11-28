namespace Shooter.Core
{
    // GameKit.Core の ControlValue に入れないのは、照準時の感度と構えた武器の揺れはシューターにしか無い値のため。
    public enum ShooterControlValue
    {
        AdsSensitivity,

        ViewmodelMotionIntensity,
    }
}

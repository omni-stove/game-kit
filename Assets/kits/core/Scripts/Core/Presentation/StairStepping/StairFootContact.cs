namespace GameKit.Core
{
    public enum StairFootContact
    {
        Planted = 0,

        // このフレームで浮いた。着地点を予測して決める時点。
        Lifted = 1,

        Swinging = 2,

        // このフレームで着いた。
        Landed = 3,
    }
}

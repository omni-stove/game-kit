namespace GameKit.Core
{
    public enum CameraShotMotionKind
    {
        Hold,

        // 量は、ショットの間に前へ進む距離 (後ろへは負)。
        Dolly,

        // 量は、見る先を中心に上の軸のまわりを回る角度 (度)。
        Orbit,

        // 量は、その場で上の軸のまわりに向きを回す角度 (度)。
        Pan,
    }
}
